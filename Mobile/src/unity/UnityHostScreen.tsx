import UnityView from '@azesmway/react-native-unity';
import { ArrowLeft } from 'lucide-react-native';
import React, { useCallback, useEffect, useRef, useState } from 'react';
import { BackHandler, Pressable, StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { UnityBridge } from './UnityBridge';

class ReusableUnityView extends UnityView {
  componentWillUnmount() {
    // Keep the native player alive so reopening AR can resume the same scene.
    this.pauseUnity(true);
  }
}

/** Full-screen host for the Unity view: the view plus the app's usual round back button, nothing else. */
export const UnityHostScreen: React.FC = () => {
  const insets = useSafeAreaInsets();
  const unityRef = useRef<UnityView>(null);
  const startTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const scanTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [status, setStatus] = useState('Starting camera and Vuforia…');
  const [error, setError] = useState<string | null>(null);
  const [tracking, setTracking] = useState(false);
  const [noTarget, setNoTarget] = useState(false);

  const clearTimers = useCallback(() => {
    if (startTimer.current) {
      clearTimeout(startTimer.current);
      startTimer.current = null;
    }
    if (scanTimer.current) {
      clearTimeout(scanTimer.current);
      scanTimer.current = null;
    }
  }, []);

  const beginStartTimer = useCallback(() => {
    clearTimers();
    startTimer.current = setTimeout(
      () => setError('Unity did not report a ready Vuforia session. Please retry.'),
      20000
    );
  }, [clearTimers]);

  const handleRetry = () => {
    setError(null);
    setTracking(false);
    setNoTarget(false);
    setStatus('Starting camera and Vuforia…');
    beginStartTimer();
    UnityBridge.retry();
  };

  useEffect(() => {
    unityRef.current?.resumeUnity();
    beginStartTimer();
    const unsubscribe = UnityBridge.subscribe((message) => {
      if (message.type === 'state') {
        if (message.name === 'preview_opened') {
          clearTimers();
          setTracking(false);
          setNoTarget(false);
          setError(null);
          setStatus('');
        }
        if (message.name === 'initializing') setStatus('Starting camera and Vuforia…');
        if (message.name === 'scanning') {
          if (startTimer.current) {
            clearTimeout(startTimer.current);
            startTimer.current = null;
          }
          setStatus('Point the camera at the selected textbook diagram.');
          setError(null);
          setNoTarget(false);
          if (scanTimer.current) clearTimeout(scanTimer.current);
          scanTimer.current = setTimeout(() => { setNoTarget(true); setStatus('Image target not detected. Improve lighting and hold the selected diagram inside the camera view.'); }, 15000);
        }
      }
      if (message.type === 'tracking') {
        if (startTimer.current) {
          clearTimeout(startTimer.current);
          startTimer.current = null;
        }
        setTracking(message.state === 'found');
        if (scanTimer.current) {
          clearTimeout(scanTimer.current);
          scanTimer.current = null;
        }
        setNoTarget(false);
        setStatus(message.state === 'found' ? '' : 'Target lost. Point the camera at the diagram again.');
      }
      if (message.type === 'error') {
        clearTimers();
        const messages: Record<string, string> = {
          camera_denied: 'Camera access was denied. Grant camera permission in Android settings and retry.',
          camera_unavailable: 'The camera is unavailable. Close other camera apps and retry.',
          vuforia_license: 'Vuforia could not validate its license. Configure the Vuforia App License Key in the Unity project.',
          vuforia_initialization: 'Vuforia could not start. Please retry the AR session.',
          vuforia_device_unsupported: 'Vuforia does not support this device configuration.',
          vuforia_configuration: 'The Vuforia camera or image targets are missing from this build.',
          no_image_target: message.message,
          no_vuforia: 'The Vuforia AR scene is missing from this build.',
        };
        setError(messages[message.code] || message.message || 'AR could not start. Please retry.');
      }
    });
    UnityBridge.attach(unityRef);
    const sub = BackHandler.addEventListener('hardwareBackPress', () => {
      UnityBridge.close(); // sends {"type":"stop"} then pops this screen
      return true;
    });
    return () => {
      sub.remove();
      clearTimers();
      unsubscribe();
      // Also covers swipe-back / programmatic pops. Unity is left loaded (parked) for the next open;
      // it cannot be unloaded and booted again in the same process.
      UnityBridge.send({ type: 'stop' });
      UnityBridge.detach();
    };
  }, [beginStartTimer, clearTimers]);

  return (
    <View style={styles.root}>
      <ReusableUnityView
        ref={unityRef}
        style={StyleSheet.absoluteFill}
        onUnityMessage={(e) => UnityBridge.handleNativeMessage(e.nativeEvent.message)}
      />
      <View style={[styles.top, { paddingTop: Math.max(insets.top, 16) }]} pointerEvents="box-none">
        <Pressable
          onPress={() => UnityBridge.close()}
          className="w-11 h-11 rounded-full bg-white items-center justify-center shadow-md active:bg-gray-100 border border-[#E2E8F0]"
        >
          <ArrowLeft size={20} color="#0F172A" />
        </Pressable>
      </View>
      {!tracking && !error && status !== '' && <View style={styles.status}><Text style={styles.statusText}>{status}</Text>
        {noTarget && <Pressable style={styles.retryCamera} onPress={handleRetry}><Text style={styles.actionText}>Retry camera</Text></Pressable>}
      </View>}
      {error && <View style={styles.errorPanel}>
        <Text style={styles.errorTitle}>AR could not start</Text>
        <Text style={styles.errorText}>{error}</Text>
        <View style={styles.actions}>
          <Pressable style={styles.action} onPress={handleRetry}><Text style={styles.actionText}>Retry</Text></Pressable>
          <Pressable style={styles.action} onPress={() => UnityBridge.close()}><Text style={styles.actionText}>Back to diagram</Text></Pressable>
        </View>
      </View>}
    </View>
  );
};

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: '#000' },
  top: { position: 'absolute', top: 0, left: 20, right: 20 },
  status: { position: 'absolute', bottom: 48, left: 20, right: 20, backgroundColor: '#0F172ACC', borderRadius: 12, padding: 14 },
  statusText: { color: '#FFFFFF', textAlign: 'center', fontSize: 14 },
  retryCamera: { alignSelf: 'center', backgroundColor: '#2563EB', borderRadius: 8, paddingHorizontal: 16, paddingVertical: 10, marginTop: 12 },
  errorPanel: { position: 'absolute', bottom: 36, left: 20, right: 20, backgroundColor: '#0F172A', borderRadius: 16, padding: 18 },
  errorTitle: { color: '#FFFFFF', fontWeight: '700', fontSize: 17, marginBottom: 8 },
  errorText: { color: '#E2E8F0', fontSize: 14, lineHeight: 20 },
  actions: { flexDirection: 'row', gap: 10, marginTop: 16 },
  action: { backgroundColor: '#2563EB', borderRadius: 8, paddingHorizontal: 16, paddingVertical: 10 },
  actionText: { color: '#FFFFFF', fontWeight: '700' },
});

export default UnityHostScreen;
