import { fetch as expoFetch } from 'expo/fetch';
import { Platform } from 'react-native';
import { DEFAULT_AI_PROMPTS } from '../data/aiResponses';
import { ChatMessage } from '../types';
import { INTERNET_REQUIRED_MESSAGE, isInternetAvailable } from './connectivity';

const DEFAULT_API_BASE_URL = 'https://phyxara-production.up.railway.app';
const TUTOR_TIMEOUT_MS = 50000;
const TUTOR_STREAM_TIMEOUT_MS = 60000;

export class TutorApiError extends Error {
  constructor(
    message: string,
    public readonly kind: 'offline' | 'timeout' | 'server' | 'unavailable' | 'cancelled',
    public readonly status?: number
  ) {
    super(message);
    this.name = 'TutorApiError';
  }
}

export function getTutorApiBaseUrl(): string {
  let base =
    process.env.EXPO_PUBLIC_LEARNING_API_URL ||
    process.env.EXPO_PUBLIC_DIAGRAM_MATCH_URL?.replace(/\/api\/[^/]+\/?$/, '') ||
    DEFAULT_API_BASE_URL;

  if (
    Platform.OS === 'web' &&
    typeof window !== 'undefined' &&
    ['localhost', '127.0.0.1'].includes(window.location.hostname) &&
    /^https?:\/\/(?:10\.|192\.168\.|172\.(?:1[6-9]|2\d|3[01])\.)/.test(base)
  ) {
    const configured = new URL(base);
    base = `${configured.protocol}//${window.location.hostname}:${configured.port || '5001'}`;
  }

  return base.replace(/\/$/, '');
}

export interface AskTutorOptions {
  history?: Pick<ChatMessage, 'sender' | 'text'>[];
  topicName?: string;
  signal?: AbortSignal;
}

function tutorRequestBody(question: string, options: AskTutorOptions) {
  return JSON.stringify({
    question,
    history: (options.history || []).slice(-6).map((item) => ({
      sender: item.sender,
      text: item.text.slice(0, 600),
    })),
    ...(options.topicName ? { topicName: options.topicName } : {}),
  });
}

export const aiService = {
  askTutor: async (question: string, options: AskTutorOptions = {}): Promise<ChatMessage> => {
    const trimmed = question.trim();
    if (!trimmed) {
      throw new TutorApiError('Please enter a physics question.', 'server', 400);
    }

    if (!(await isInternetAvailable())) {
      throw new TutorApiError(INTERNET_REQUIRED_MESSAGE, 'offline');
    }

    const baseUrl = getTutorApiBaseUrl();
    const controller = new AbortController();
    const abort = () => controller.abort();
    options.signal?.addEventListener('abort', abort, { once: true });
    if (options.signal?.aborted) controller.abort();
    const timeout = setTimeout(() => controller.abort(), TUTOR_TIMEOUT_MS);

    try {
      const response = await fetch(`${baseUrl}/api/ai-tutor`, {
        method: 'POST',
        signal: controller.signal,
        headers: {
          Accept: 'application/json',
          'Content-Type': 'application/json',
        },
        body: tutorRequestBody(trimmed, options),
      });

      const rawText = await response.text();
      let payload: {
        success?: boolean;
        reply?: string;
        answer?: string;
        response?: string;
        message?: string;
        error?: string;
        hasModelPreview?: boolean;
      } | null = null;

      try {
        payload = rawText ? JSON.parse(rawText) : null;
      } catch {
        payload = null;
      }

      if (response.status === 404) {
        throw new TutorApiError(
          'AI Tutor endpoint (/api/ai-tutor) is not deployed on the backend server yet.',
          'unavailable',
          404
        );
      }

      const replyText = (
        payload?.reply ||
        payload?.answer ||
        payload?.response ||
        (!payload?.error ? payload?.message : '') ||
        ''
      ).trim();

      if (!response.ok || payload?.success === false || !replyText) {
        throw new TutorApiError(
          payload?.error || `AI Tutor service returned an error (${response.status}). Please try again.`,
          'server',
          response.status
        );
      }

      return {
        id: `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
        sender: 'tutor',
        text: replyText,
        timestamp: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
        hasModelPreview: Boolean(payload?.hasModelPreview),
      };
    } catch (error) {
      if (options.signal?.aborted) throw new TutorApiError('Response stopped.', 'cancelled');
      if (error instanceof TutorApiError) throw error;
      if ((error as { name?: string } | null)?.name === 'AbortError') {
        throw new TutorApiError('The AI Tutor took too long to respond. Please try again.', 'timeout');
      }
      throw new TutorApiError(
        'Could not connect to the AI Tutor server. Please check your internet connection and try again.',
        'offline'
      );
    } finally {
      clearTimeout(timeout);
      options.signal?.removeEventListener('abort', abort);
    }
  },

  streamTutor: async (
    question: string,
    options: AskTutorOptions,
    onDelta: (text: string) => void,
    signal?: AbortSignal
  ): Promise<ChatMessage> => {
    const trimmed = question.trim();
    if (!trimmed) throw new TutorApiError('Please enter a physics question.', 'server', 400);
    if (!(await isInternetAvailable())) throw new TutorApiError(INTERNET_REQUIRED_MESSAGE, 'offline');
    if (signal?.aborted) throw new TutorApiError('Response stopped.', 'cancelled');

    const controller = new AbortController();
    const abort = () => controller.abort();
    signal?.addEventListener('abort', abort, { once: true });
    const timeout = setTimeout(abort, TUTOR_STREAM_TIMEOUT_MS);
    try {
      const response = await expoFetch(`${getTutorApiBaseUrl()}/api/ai-tutor/stream`, {
        method: 'POST',
        signal: controller.signal,
        headers: { Accept: 'text/event-stream', 'Content-Type': 'application/json' },
        body: tutorRequestBody(trimmed, options),
      });
      if (response.status === 404) return aiService.askTutor(trimmed, { ...options, signal });
      if (!response.ok) {
        let message = `AI Tutor server returned ${response.status}. Please retry.`;
        try {
          const payload = await response.json();
          if (typeof payload?.error === 'string') message = payload.error;
        } catch { /* Keep the status message. */ }
        throw new TutorApiError(message, 'server', response.status);
      }
      if (!response.body) throw new TutorApiError('AI Tutor stream is unavailable. Please retry.', 'unavailable');

      const reader = response.body.getReader();
      const decoder = new TextDecoder();
      let pending = '';
      let finalReply = '';
      let hasModelPreview = false;
      let completed = false;
      const processFrame = (frame: string) => {
        const event = frame.split('\n').find((line) => line.startsWith('event:'))?.slice(6).trim();
        const dataText = frame.split('\n').filter((line) => line.startsWith('data:'))
          .map((line) => line.slice(5).trimStart()).join('\n');
        if (!event || !dataText) return;
        const data = JSON.parse(dataText);
        if (event === 'delta' && typeof data.text === 'string') {
          finalReply += data.text;
          onDelta(data.text);
        } else if (event === 'done') {
          finalReply = typeof data.reply === 'string' ? data.reply : finalReply;
          hasModelPreview = Boolean(data.hasModelPreview);
          completed = true;
        } else if (event === 'error') {
          throw new TutorApiError(data.message || 'AI Tutor is temporarily unavailable. Please retry.', 'server');
        }
      };
      try {
        while (true) {
          const { value, done } = await reader.read();
          if (done) break;
          pending = (pending + decoder.decode(value, { stream: true })).replace(/\r\n/g, '\n');
          let boundary;
          while ((boundary = pending.indexOf('\n\n')) >= 0) {
            processFrame(pending.slice(0, boundary));
            pending = pending.slice(boundary + 2);
          }
        }
        pending += decoder.decode();
        if (pending.trim()) processFrame(pending);
      } finally {
        reader.releaseLock();
      }
      if (!completed || !finalReply.trim()) {
        throw new TutorApiError('The AI response was interrupted. Please retry.', 'server');
      }
      return {
        id: `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
        sender: 'tutor',
        text: finalReply.trim(),
        timestamp: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
        hasModelPreview,
      };
    } catch (error) {
      if (signal?.aborted) throw new TutorApiError('Response stopped.', 'cancelled');
      if (error instanceof TutorApiError) throw error;
      if ((error as { name?: string } | null)?.name === 'AbortError') {
        throw new TutorApiError('The AI Tutor took too long to respond. Please retry.', 'timeout');
      }
      throw new TutorApiError('Could not connect to the AI Tutor server. Please check your connection.', 'offline');
    } finally {
      clearTimeout(timeout);
      signal?.removeEventListener('abort', abort);
    }
  },

  getSuggestedPrompts: (): string[] => {
    return DEFAULT_AI_PROMPTS;
  },
};

export default aiService;
