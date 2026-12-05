// Integration config. Everything comes from env (EXPO_PUBLIC_*); nothing secret belongs here.
import { Platform } from 'react-native';

export const unityConfig = {
  /** Master switch. When false the existing scanner/upload behaviour is untouched. */
  enabled: process.env.EXPO_PUBLIC_UNITY_ENABLED !== 'false',

  /** Experiment opened by the scan action; Unity then matches the printed page to its reference image. */
  defaultExperimentId: process.env.EXPO_PUBLIC_UNITY_DEFAULT_EXPERIMENT ?? 'exp3_micrometer',

  /** 'mock' (dev builds only) or 'remote'. */
  matcher: (process.env.EXPO_PUBLIC_DIAGRAM_MATCHER ?? (__DEV__ ? 'mock' : 'remote')) as 'mock' | 'remote',

  /** Backend endpoint for RemoteMatcher. */
  matchUrl: process.env.EXPO_PUBLIC_DIAGRAM_MATCH_URL ?? '',

  /** Below this, an upload is treated as "not recognised". */
  minConfidence: Number(process.env.EXPO_PUBLIC_DIAGRAM_MIN_CONFIDENCE ?? '0.6'),
};

export function getDiagramMatchUrl(): string {
  const configured = unityConfig.matchUrl;
  if (Platform.OS !== 'web' || typeof window === 'undefined' || !configured ||
      !['localhost', '127.0.0.1'].includes(window.location.hostname)) return configured;

  // The local web preview should use the backend running beside Expo. The
  // production URL remains bundled for Android and deployed web builds.
  if (__DEV__ && configured.startsWith('https://phyxara-production.up.railway.app/')) {
    return `http://${window.location.hostname}:5001/api/recognize-diagram`;
  }

  try {
    const url = new URL(configured);
    // The web preview and backend run on this computer. A bundled LAN address can become stale.
    if (/^(?:10\.|192\.168\.|172\.(?:1[6-9]|2\d|3[01])\.)/.test(url.hostname)) {
      url.hostname = window.location.hostname;
    }
    return url.toString();
  } catch {
    return configured;
  }
}
