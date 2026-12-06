import { useAuth } from '@clerk/expo';
import { useRouter } from 'expo-router';
import { useEffect, useState } from 'react';
import { Platform } from 'react-native';
import { SplashScreen } from '../src/screens/SplashScreen';
import { authService } from '../src/services/authService';

export default function IndexRoute() {
  const { isLoaded, isSignedIn } = useAuth();
  const [timedOut, setTimedOut] = useState(false);
  const router = useRouter();

  useEffect(() => {
    if (isLoaded) return;
    const timer = setTimeout(() => setTimedOut(true), 8000);
    return () => clearTimeout(timer);
  }, [isLoaded]);

  useEffect(() => {
    if (!isLoaded && !timedOut) return;
    if (isSignedIn) {
      router.replace('/(tabs)');
      return;
    }
    let current = true;
    void authService.isOnboardingDone().then(done => {
      if (current) router.replace(done ? '/login' : '/onboarding');
    });
    return () => { current = false; };
  }, [isLoaded, isSignedIn, router, timedOut]);

  return Platform.OS === 'web' ? <SplashScreen autoNavigate={false} /> : null;
}
