import { useAuth } from '@clerk/expo';
import AsyncStorage from '@react-native-async-storage/async-storage';
import * as Network from 'expo-network';
import { useFocusEffect } from 'expo-router';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Platform } from 'react-native';
import { applyPracticalEvent, emptyPracticalState, practicalAchievements, practicalStatistics, type PracticalEvent, type PracticalState } from '../data/practicalProgress';
import { class9Labs } from '../data/class9Labs';
import { SINDH_PHYSICS_CHAPTERS, type PhysicsChapter } from '../data/physicsTopics';
import { isInternetAvailable } from './connectivity';

export interface Achievement {
  id: string;
  title: string;
  description: string;
  icon: string;
  unlocked: boolean;
  progress: number;
  category: 'Explorer' | 'Mastery' | 'Streak';
  rewardXP: number;
}

export const emptyStats = {
  xp: 0, streak: 0, questionsAnswered: 0, quizzesCompleted: 0,
  chaptersCompleted: 0, modelsExplored: 0, overallProgress: 0,
};
export type UserStats = typeof emptyStats;

export interface Progress {
  stats: UserStats;
  achievements: Achievement[];
  completedTopicIds: string[];
}
export interface Home extends Progress {
  topic: PhysicsChapter;
  featured: PhysicsChapter;
}
export const defaultPreferences = { classLevel: 'Class 9', timeZone: 'Asia/Karachi', reminders: false };
export type Preferences = typeof defaultPreferences;

type Submission =
  | { kind: 'topic_open' | 'topic_complete' | 'scan'; target: string }
  | { kind: 'quiz'; answers: string[] }
  | { kind: 'practical'; number: number; event: PracticalEvent };

export function newEventId() {
  return Date.now().toString(36) + '-' + Math.random().toString(36).slice(2);
}

class RequestError extends Error {
  constructor(public status: number) {
    super('Learning API returned ' + status);
  }
}

const activeFlushes = new Map<string, Promise<void>>();

export async function learningRequest<T>(path: string, options?: RequestInit): Promise<T> {
  if (!(await isInternetAvailable())) throw new Error('Internet connection required');
  let base = process.env.EXPO_PUBLIC_LEARNING_API_URL ||
    process.env.EXPO_PUBLIC_DIAGRAM_MATCH_URL?.replace(/\/api\/[^/]+\/?$/, '') ||
    'https://phyxara-production.up.railway.app';
  if (!base) throw new Error('Learning API URL is missing');
  // The web preview runs on this computer even when its bundled LAN IP is stale.
  if (Platform.OS === 'web' && typeof window !== 'undefined' &&
      ['localhost', '127.0.0.1'].includes(window.location.hostname) &&
      /^https?:\/\/(?:10\.|192\.168\.|172\.(?:1[6-9]|2\d|3[01])\.)/.test(base)) {
    const configured = new URL(base);
    base = `${configured.protocol}//${window.location.hostname}:${configured.port || '5001'}`;
  }
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 8000);
  try {
    const response = await fetch(base.replace(/\/$/, '') + '/api/v1' + path, {
      ...options,
      signal: controller.signal,
      headers: { 'Content-Type': 'application/json', ...options?.headers },
    });
    if (!response.ok) throw new RequestError(response.status);
    return await response.json();
  } finally {
    clearTimeout(timeout);
  }
}

export function useLearningAccount() {
  const { getToken, sessionId, userId } = useAuth();
  const tokenGetter = useRef(getToken);

  // Clerk Expo wraps getToken on each render. Refresh on session changes, not wrapper changes.
  useEffect(() => {
    tokenGetter.current = getToken;
  }, [getToken]);
  const request = useCallback(async <T,>(path: string, options?: RequestInit) => {
    if (!sessionId || !userId) throw new Error('Sign in required');
    const token = await tokenGetter.current();
    if (!token) throw new Error('Sign in required');
    return learningRequest<T>(path, {
      ...options,
      headers: { Authorization: 'Bearer ' + token, 'X-PhyXara-Account': userId },
    });
  }, [sessionId, userId]);

  const prefix = userId ? '@phyxara_queue:' + userId + ':' : null;
  const flush = useCallback(async () => {
    if (!prefix) return;
    if (activeFlushes.has(prefix)) return activeFlushes.get(prefix);
    const pending = (async () => {
      if (!(await isInternetAvailable())) return;
      const keys = (await AsyncStorage.getAllKeys()).filter(key => key.startsWith(prefix));
      for (const [key, raw] of await AsyncStorage.multiGet([...keys].sort())) {
        if (!raw) continue;
        const event: Submission & { occurredAt: string } = JSON.parse(raw);
        try {
          const endpoint = event.kind === 'practical' ? '/practicals/' + event.number + '/events'
            : event.kind === 'quiz' ? '/quiz-attempts' : '/activity';
          const payload = event.kind === 'practical' ? { ...event.event, occurredAt: event.occurredAt } : event;
          await request(endpoint, {
            method: 'POST',
            body: JSON.stringify({ ...payload, eventId: key.slice(prefix.length) }),
          });
        } catch (error) {
          // A rejected item stays on disk; it must not block later valid items.
          if (error instanceof RequestError && [400, 409].includes(error.status)) continue;
          return;
        }
        await AsyncStorage.removeItem(key);
      }
    })();
    activeFlushes.set(prefix, pending);
    try { await pending; } finally { activeFlushes.delete(prefix); }
  }, [prefix, request]);

  useEffect(() => {
    if (!prefix) return;
    const tryFlush = () => { void flush().catch(error => console.warn('Learning sync failed', error)); };
    void isInternetAvailable().then(online => { if (online) tryFlush(); });
    const subscription = Network.addNetworkStateListener(state => {
      if (state.isConnected !== false && state.isInternetReachable !== false) tryFlush();
    });
    return () => subscription.remove();
  }, [prefix, flush]);

  const record = useCallback(async (event: Submission, eventId = newEventId()) => {
    if (!prefix || !userId) throw new Error('Sign in required');
    const payload = JSON.stringify({ ...event, occurredAt: new Date().toISOString() });
    if (event.kind === 'topic_complete') {
      await AsyncStorage.multiSet([
        [prefix + eventId, payload],
        ['@phyxara_completed:' + userId + ':' + event.target, '1'],
      ]);
    } else if (event.kind === 'practical') {
      await AsyncStorage.multiSet([[prefix + eventId, payload], [practicalLocalPrefix(userId, event.number) + eventId, payload]]);
    } else {
      await AsyncStorage.setItem(prefix + eventId, payload);
    }
    void flush().catch(error => console.warn("Learning sync failed", error));
  }, [prefix, flush, userId]);

  return { userId, request, record, flush };
}

function practicalLocalPrefix(userId: string, number: number) {
  return '@phyxara_practical:' + userId + ':' + number + ':';
}

export function useLearningData<T>(path: string) {
  const { userId, request, flush } = useLearningAccount();
  const [result, setResult] = useState<{ owner: string; data: T }>();
  const [failedOwner, setFailedOwner] = useState<string>();
  const [revision, setRevision] = useState(0);

  useFocusEffect(useCallback(() => {
    if (!userId) return;
    let current = true;
    setFailedOwner(undefined);
    const cacheKey = '@phyxara_snapshot:' + userId + ':' + path;
    const completionPrefix = '@phyxara_completed:' + userId + ':';
    const practicalNumber = Number(path.match(/^\/practicals\/(\d+)\/state$/)?.[1]);
    const isProgress = path === '/home' || path === '/progress';
    const practicalPrefix = practicalLocalPrefix(userId, practicalNumber);
    const mergeLocal = async (data: T | undefined, acknowledged = new Set<string>()) => {
      if (practicalNumber) {
        const keys = (await AsyncStorage.getAllKeys()).filter(key => key.startsWith(practicalPrefix));
        if (!keys.length) return (data ?? emptyPracticalState) as T;
        const entries = (await AsyncStorage.multiGet(keys)).flatMap(([key, raw]) => {
          if (!raw) return [];
          const { event, occurredAt } = JSON.parse(raw) as { event: PracticalEvent; occurredAt: string };
          return [{ id: key.slice(practicalPrefix.length), key, event, occurredAt }];
        }).sort((a, b) => a.occurredAt.localeCompare(b.occurredAt) || a.id.localeCompare(b.id));
        const active = entries.filter(entry => !acknowledged.has(entry.key));
        return active.reduce((state, entry) => applyPracticalEvent(state, practicalNumber, entry.event, entry.id, entry.occurredAt),
          (data as PracticalState | undefined) ?? emptyPracticalState) as T;
      }
      if (!isProgress) return data;
      const progress = data as Progress | undefined;
      const local = (await AsyncStorage.getAllKeys()).filter(key => key.startsWith(completionPrefix))
        .map(key => key.slice(completionPrefix.length));
      const completedTopicIds = [...new Set([...(progress?.completedTopicIds ?? []), ...local])];
      return {
        ...data,
        completedTopicIds,
        achievements: progress?.achievements ?? [],
        stats: { ...emptyStats, ...progress?.stats, chaptersCompleted: completedTopicIds.length,
          overallProgress: Math.round(100 * completedTopicIds.length / SINDH_PHYSICS_CHAPTERS.length) },
      } as T;
    };
    const refresh = async () => {
      try {
        const cached = await AsyncStorage.getItem(cacheKey);
        const local = await mergeLocal(cached ? JSON.parse(cached) as T : undefined);
        if (current && local) setResult({ owner: userId, data: local });
        if (!(await isInternetAvailable())) return;
        await flush();
        const acknowledged = new Set<string>();
        if (practicalNumber) {
          const keys = new Set(await AsyncStorage.getAllKeys());
          for (const key of keys) {
            if (key.startsWith(practicalPrefix) && !keys.has('@phyxara_queue:' + userId + ':' + key.slice(practicalPrefix.length))) {
              acknowledged.add(key);
            }
          }
        }
        const data = await request<T>(path);
        if (!current) return;
        await AsyncStorage.setItem(cacheKey, JSON.stringify(data));
        const merged = await mergeLocal(data, acknowledged);
        if (acknowledged.size) await AsyncStorage.multiRemove([...acknowledged]);
        if (current && merged) setResult({ owner: userId, data: merged });
      } catch {
        if (current) setFailedOwner(userId);
      }
    };
    void refresh();
    return () => { current = false; };
  }, [userId, request, flush, path, revision]));

  return {
    data: result?.owner === userId ? result?.data : undefined,
    failed: Boolean(userId && failedOwner === userId),
    retry: () => setRevision(value => value + 1),
  };
}


export function usePracticalOverview() {
  const { userId, request, flush } = useLearningAccount();
  const [result, setResult] = useState<{ owner: string; states: PracticalState[] }>();

  useFocusEffect(useCallback(() => {
    if (!userId) return;
    const owner = userId;
    let current = true;
    const snapshotKey = (number: number) => '@phyxara_snapshot:' + owner + ':/practicals/' + number + '/state';

    async function loadSaved() {
      const keys = await AsyncStorage.getAllKeys();
      const snapshots = class9Labs.map((_, index) => snapshotKey(index + 1));
      const eventKeys = keys.filter(key => key.startsWith('@phyxara_practical:' + owner + ':'));
      const values = new Map(await AsyncStorage.multiGet([...snapshots, ...eventKeys]));
      const states = class9Labs.map((_, index) => {
        const number = index + 1;
        const raw = values.get(snapshotKey(number));
        let state: PracticalState = raw ? { ...emptyPracticalState, ...JSON.parse(raw) } : emptyPracticalState;
        const prefix = practicalLocalPrefix(owner, number);
        const events = eventKeys.filter(key => key.startsWith(prefix)).flatMap(key => {
          const rawEvent = values.get(key);
          if (!rawEvent) return [];
          const payload = JSON.parse(rawEvent) as { event: PracticalEvent; occurredAt: string };
          return [{ ...payload, id: key.slice(prefix.length) }];
        }).sort((a, b) => a.occurredAt.localeCompare(b.occurredAt) || a.id.localeCompare(b.id));
        for (const event of events) {
          state = applyPracticalEvent(state, number, event.event, event.id, event.occurredAt);
        }
        return state;
      });
      if (current) setResult({ owner, states });
    }

    async function refresh() {
      try {
        await loadSaved();
        if (!current) return;
        if (!(await isInternetAvailable())) return;
        await flush();
        const savedKeys = new Set(await AsyncStorage.getAllKeys());
        const acknowledged = [...savedKeys].filter(key => key.startsWith('@phyxara_practical:' + owner + ':') &&
          !savedKeys.has('@phyxara_queue:' + owner + ':' + key.slice(key.lastIndexOf(':') + 1)));
        await Promise.allSettled(class9Labs.map(async (_, index) => {
          const number = index + 1;
          const state = await request<PracticalState>('/practicals/' + number + '/state');
          if (!current) return;
          await AsyncStorage.setItem(snapshotKey(number), JSON.stringify(state));
          const synced = acknowledged.filter(key => key.startsWith(practicalLocalPrefix(owner, number)));
          if (synced.length) await AsyncStorage.multiRemove(synced);
        }));
        if (current) await loadSaved();
      } catch (error) {
        console.warn('Practical overview could not refresh', error);
      }
    }

    void refresh();
    return () => { current = false; };
  }, [userId, request, flush]));

  const states = (result?.owner === userId ? result?.states : undefined) ?? [];
  const completedSections = states.reduce((total, state) => total +
    Number(state.learned) + Number(state.viewed) + Number(state.calculated) + Number(state.attempts.length > 0), 0);
  const statistics = practicalStatistics(states, states.find(state => state.timeZone)?.timeZone);
  return {
    statistics,
    practicalProgress: class9Labs.map((_, index) => {
      const state = states[index] ?? emptyPracticalState;
      return 25 * (Number(state.learned) + Number(state.viewed) + Number(state.calculated) + Number(state.attempts.length > 0));
    }),
    loaded: Boolean(userId && result?.owner === userId),
    percentage: Math.round(100 * completedSections / (class9Labs.length * 4)),
    completed: states.filter(state => state.learned && state.viewed && state.calculated && state.attempts.length > 0).length,
    questionsAnswered: statistics.questionsAnswered,
    total: class9Labs.length,
    completedSections,
    achievements: practicalAchievements(states),
  };
}
