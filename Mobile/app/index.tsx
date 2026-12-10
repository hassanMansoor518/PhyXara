import { useAuth } from '@clerk/expo';
import { useRouter } from 'expo-router';
import * as NativeSplashScreen from 'expo-splash-screen';
import { useCallback, useEffect, useRef, useState } from 'react';
import { Platform } from 'react-native';
import { SplashScreen } from '../src/screens/SplashScreen';
import { authService } from '../src/services/authService';

const MIN_SPLASH_MS = 750;

export default function IndexRoute() {
  const { isLoaded, isSignedIn } = useAuth();
  const [timedOut, setTimedOut] = useState(false);
  const [splashLaidOut, setSplashLaidOut] = useState(false);
  const [readyToNavigate, setReadyToNavigate] = useState(false);
  const didRevealSplash = useRef(false);
  const router = useRouter();

  const showSplash = useCallback(() => {
    if (didRevealSplash.current) return;
    didRevealSplash.current = true;
    if (Platform.OS !== 'web') NativeSplashScreen.hide();
    setSplashLaidOut(true);
  }, []);

  useEffect(() => {
    if (!splashLaidOut) return;
    const timer = setTimeout(() => setReadyToNavigate(true), MIN_SPLASH_MS);
    return () => clearTimeout(timer);
  }, [splashLaidOut]);

  useEffect(() => {
    if (isLoaded) return;
    const timer = setTimeout(() => setTimedOut(true), 8000);
    return () => clearTimeout(timer);
  }, [isLoaded]);

  useEffect(() => {
    if (!readyToNavigate || (!isLoaded && !timedOut)) return;
    if (isSignedIn) {
      router.replace('/(tabs)');
      return;
    }
    let current = true;
    void authService.isOnboardingDone().then(done => {
      if (current) router.replace(done ? '/login' : '/onboarding');
    });
    return () => { current = false; };
  }, [isLoaded, isSignedIn, readyToNavigate, router, timedOut]);

  return <SplashScreen onLayout={showSplash} />;
}
