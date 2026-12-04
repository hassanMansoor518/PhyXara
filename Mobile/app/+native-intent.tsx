export function redirectSystemPath({ path }: { path: string; initial: boolean }) {
  try {
    const url = new URL(path, 'phyxara://');
    const isOAuthCallback = url.protocol === 'phyxara:' &&
      (url.hostname === 'oauth-native-callback' || url.pathname === '/oauth-native-callback');

    // Clerk handles the original callback URL and activates the session.
    // Keep Router on a real screen while that existing flow completes.
    return isOAuthCallback ? '/login' : path;
  } catch {
    return path;
  }
}
