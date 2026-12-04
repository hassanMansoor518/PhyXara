import * as Network from 'expo-network';
import { Alert } from 'react-native';

export const INTERNET_REQUIRED_MESSAGE = 'Internet connection required. Please connect to the internet and try again.';

// A connectivity flag is only a hint. Callers must still handle failed requests.
export async function isInternetAvailable(): Promise<boolean> {
  try {
    const state = await Network.getNetworkStateAsync();
    return state.isConnected !== false && state.isInternetReachable !== false;
  } catch {
    return true;
  }
}

export function isNetworkFailure(error: unknown): boolean {
  const candidate = error as { name?: string; message?: string; code?: string; errors?: { code?: string }[] } | null;
  return candidate?.code === 'network_error' || candidate?.errors?.[0]?.code === 'network_error' ||
    candidate?.name === 'AbortError' ||
    /network|failed to fetch|timeout|offline|connection/i.test(candidate?.message ?? '');
}

export function showInternetRequired(retry?: () => void) {
  Alert.alert('Internet required', INTERNET_REQUIRED_MESSAGE,
    retry ? [{ text: 'Cancel', style: 'cancel' }, { text: 'Retry', onPress: retry }] : [{ text: 'OK' }]);
}
