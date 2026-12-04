import AsyncStorage from '@react-native-async-storage/async-storage';
import { useAuth } from '@clerk/expo';
import { useCallback, useEffect, useState } from 'react';
import { applyPracticalEvent, emptyPracticalState, type PracticalEvent, type PracticalState } from './practicalProgress';
import { class10PracticalId } from './class10Labs';
import { newEventId } from '../services/learningService';

const progressListeners = new Map<string, Set<(state: PracticalState) => void>>();

// The existing server exposes Class 9 practical endpoints only. Keep Class 10
// attempts on this device until a Class 10 server API exists.
export function useClass10Progress(number: number) {
  const { userId } = useAuth();
  const key = userId ? '@phyxara_class10_progress:' + userId + ':' + number : null;
  const [state, setState] = useState<PracticalState>(emptyPracticalState);

  useEffect(() => {
    if (!key) {
      setState(emptyPracticalState);
      return;
    }
    let current = true;
    const listeners = progressListeners.get(key) ?? new Set<(state: PracticalState) => void>();
    listeners.add(setState);
    progressListeners.set(key, listeners);
    AsyncStorage.getItem(key).then(raw => {
      if (current) setState(raw ? { ...emptyPracticalState, ...JSON.parse(raw) } : emptyPracticalState);
    }).catch(error => console.warn('Class 10 progress could not load', error));
    return () => {
      current = false;
      listeners.delete(setState);
      if (!listeners.size) progressListeners.delete(key);
    };
  }, [key]);

  const save = useCallback(async (event: PracticalEvent, eventId = newEventId()) => {
    if (!key) throw new Error('Sign in required');
    const raw = await AsyncStorage.getItem(key);
    const previous = raw ? { ...emptyPracticalState, ...JSON.parse(raw) } as PracticalState : emptyPracticalState;
    const next = applyPracticalEvent(previous, class10PracticalId(number), event, eventId, new Date().toISOString());
    await AsyncStorage.setItem(key, JSON.stringify(next));
    setState(next);
    progressListeners.get(key)?.forEach(listener => listener(next));
  }, [key, number]);

  return { state, save, userId };
}
