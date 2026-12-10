import '../global.css';
import { ClerkProvider, useAuth } from '@clerk/expo';
import { resourceCache } from '@clerk/expo/resource-cache';
import { tokenCache as nativeTokenCache } from '@clerk/expo/token-cache';
import { Stack, useRootNavigationState, useRouter, useSegments } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useFonts } from 'expo-font';
import * as NativeSplashScreen from 'expo-splash-screen';
import React, { useEffect } from 'react';
import { Platform } from 'react-native';
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import 'react-native-reanimated';
import { tokenCache } from '../src/services/tokenCache';

// Register before rendering so Router cannot dismiss the native artwork early.
void NativeSplashScreen.preventAutoHideAsync();

const publishableKey = process.env.EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY;

if (!publishableKey) {
  console.warn(
    'Missing EXPO_PUBLIC_CLERK_PUBLISHABLE_KEY in .env file. Please set your publishable key from the Clerk Dashboard.'
  );
}

export const unstable_settings = {
  initialRouteName: 'index',
};

function InitialLayout() {
  const { isLoaded, isSignedIn } = useAuth();
  const segments = useSegments();
  const router = useRouter();
  const navigationState = useRootNavigationState();
  const segment: string = segments[0] ?? '';
  const isEntry = segment === '' || segment === 'index' || segment === 'splash';

  useEffect(() => {
    if (!navigationState?.key || isEntry) return;
    // The splash route handles its own handoff. Deep links reveal their first screen here.
    const frame = requestAnimationFrame(() => NativeSplashScreen.hide());
    return () => cancelAnimationFrame(frame);
  }, [isEntry, navigationState?.key]);

  useEffect(() => {
    if (!isLoaded) return;

    const currentSegment = segments[0] || '';
    const protectedRoutes = [
      '(tabs)',
      'scanner',
      'unity',
      'detection',
      'motor-viewer',
      'diagram-detail',
      'exploded-view',
      'animation',
      'library',
      'electricity',
      'practical',
      'practical-10',
      'ai-tutor',
      'quiz',
      'profile',
      'progress',
      'notifications',
    ];

    const isProtectedRoute = protectedRoutes.includes(currentSegment);
    const isAuthRoute = ['login', 'register', 'forgot-password', 'onboarding'].includes(currentSegment);

    if (!isSignedIn && isProtectedRoute) {
      router.replace('/login');
    } else if (isSignedIn && isAuthRoute) {
      router.replace('/(tabs)');
    }
  }, [isLoaded, isSignedIn, router, segments]);

  return (
    <Stack screenOptions={{ headerShown: false, animation: 'fade_from_bottom' }}>
      <Stack.Screen name="index" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="splash" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="onboarding" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="login" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="register" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="forgot-password" options={{ headerShown: false, animation: 'none' }} />
      <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
      <Stack.Screen name="scanner" options={{ headerShown: false, animation: 'fade' }} />
      <Stack.Screen name="unity" options={{ headerShown: false, animation: 'fade', gestureEnabled: false }} />
      <Stack.Screen name="detection" options={{ headerShown: false, animation: 'fade' }} />
      <Stack.Screen name="motor-viewer" options={{ headerShown: false }} />
      <Stack.Screen name="diagram-detail" options={{ headerShown: false }} />
      <Stack.Screen name="exploded-view" options={{ headerShown: false }} />
      <Stack.Screen name="animation" options={{ headerShown: false }} />
      <Stack.Screen name="library" options={{ headerShown: false }} />
      <Stack.Screen name="practical" options={{ headerShown: false }} />
      <Stack.Screen name="practical-10" options={{ headerShown: false }} />
      <Stack.Screen name="electricity" options={{ headerShown: false }} />
      <Stack.Screen name="ai-tutor" options={{ headerShown: false }} />
      <Stack.Screen name="quiz" options={{ headerShown: false }} />
      <Stack.Screen name="profile" options={{ headerShown: false }} />
      <Stack.Screen name="progress" options={{ headerShown: false }} />
      <Stack.Screen name="notifications" options={{ headerShown: false }} />
    </Stack>
  );
}

export default function RootLayout() {
  const [fontsLoaded, fontError] = useFonts({
    'AuthPoppins-Bold': require('../assets/fonts/Poppins-Bold.ttf'),
    'AuthPoppins-SemiBold': require('../assets/fonts/Poppins-SemiBold.ttf'),
    'AuthInter-Regular': require('../assets/fonts/Inter-Regular.ttf'),
    'AuthInter-Medium': require('../assets/fonts/Inter-Medium.ttf'),
  });

  useEffect(() => {
    if (fontError) console.warn('Startup fonts could not load; using system fonts.', fontError);
  }, [fontError]);

  // Keep the native splash visible while bundled fonts load. Font failures
  // must still allow the app to open with its existing system fallback.
  if (!fontsLoaded && !fontError) return null;

  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      <ClerkProvider publishableKey={publishableKey || ''} tokenCache={Platform.OS === 'web' ? tokenCache : nativeTokenCache}
        __experimental_resourceCache={Platform.OS === 'web' ? undefined : resourceCache}>
        <StatusBar style="dark" />
        <InitialLayout />
      </ClerkProvider>
    </GestureHandlerRootView>
  );
}
