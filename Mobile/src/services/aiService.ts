import { Platform } from 'react-native';
import { DEFAULT_AI_PROMPTS } from '../data/aiResponses';
import { ChatMessage } from '../types';
import { INTERNET_REQUIRED_MESSAGE, isInternetAvailable } from './connectivity';

const DEFAULT_API_BASE_URL = 'https://phyxara-production.up.railway.app';
const TUTOR_TIMEOUT_MS = 50000;

export class TutorApiError extends Error {
  constructor(
    message: string,
    public readonly kind: 'offline' | 'timeout' | 'server' | 'unavailable',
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
    const timeout = setTimeout(() => controller.abort(), TUTOR_TIMEOUT_MS);

    try {
      const response = await fetch(`${baseUrl}/api/ai-tutor`, {
        method: 'POST',
        signal: controller.signal,
        headers: {
          Accept: 'application/json',
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({
          question: trimmed,
          history: (options.history || []).slice(-10).map((item) => ({
            sender: item.sender,
            text: item.text,
          })),
          ...(options.topicName ? { topicName: options.topicName } : {}),
        }),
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
    }
  },

  getSuggestedPrompts: (): string[] => {
    return DEFAULT_AI_PROMPTS;
  },
};

export default aiService;
