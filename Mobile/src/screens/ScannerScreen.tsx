import { CameraView, useCameraPermissions } from 'expo-camera';
import * as ImagePicker from 'expo-image-picker';
import { router, useFocusEffect, useIsFocused } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import {
  Camera,
  Sparkles,
} from 'lucide-react-native';
import React, { useCallback, useRef, useState } from 'react';
import { Alert, Modal, Pressable, StyleSheet, Text, View } from 'react-native';
import { PrimaryButton } from '../components/PrimaryButton';
import { ScanOverlay } from '../components/ScanOverlay';
import { scannerService, type ImageAssetData } from '../services/scannerService';

export const ScannerScreen: React.FC = () => {
  const [permission, requestPermission] = useCameraPermissions();
  const [flashMode, setFlashMode] = useState<'on' | 'off'>('off');
  const [cameraReady, setCameraReady] = useState(false);
  const [showTips, setShowTips] = useState(false);
  const cameraRef = useRef<CameraView>(null);
  const captureInProgress = useRef(false);
  const [capturing, setCapturing] = useState(false);
  const isFocused = useIsFocused();

  useFocusEffect(useCallback(() => {
    return () => {
      setFlashMode('off');
      setCameraReady(false);
    };
  }, []));

  const startDetection = (image: ImageAssetData) => {
    scannerService.setActiveImage(image);
    router.push({
      pathname: '/detection',
      params: { imageUri: image.uri, scanId: `scan_${Date.now()}` },
    });
  };

  const handleCapture = async () => {
    const camera = cameraRef.current;
    if (!isFocused || !cameraReady || !camera || captureInProgress.current) return;
    captureInProgress.current = true;
    setCapturing(true);
    try {
      const photo = await camera.takePictureAsync({ quality: 0.75, base64: true });
      if (cameraRef.current !== camera) return;
      if (!photo?.uri) throw new Error('The camera returned no photo.');
      startDetection({
        uri: photo.uri,
        width: photo.width,
        height: photo.height,
        base64: photo.base64,
        mimeType: 'image/jpeg',
      });
    } catch (err) {
      console.warn('[ScannerScreen] Camera capture error:', err);
      if (cameraRef.current === camera) {
        Alert.alert('Could not take photo', 'Try scanning again, or choose a photo from Gallery.');
      }
    } finally {
      captureInProgress.current = false;
      setCapturing(false);
    }
  };

  const handleGallery = async () => {
    if (captureInProgress.current) return;
    try {
      const picked = await ImagePicker.launchImageLibraryAsync({
        mediaTypes: ['images'],
        quality: 0.8,
        base64: true,
      });

      if (picked.canceled || !picked.assets[0]) {
        return;
      }

      const asset = picked.assets[0];
      startDetection({
        uri: asset.uri,
        width: asset.width,
        height: asset.height,
        base64: asset.base64 || undefined,
        mimeType: asset.mimeType || 'image/jpeg',
      });

    } catch (err) {
      console.warn('[ScannerScreen] Gallery selection error:', err);
    }
  };

  // Permission handling in Light Theme
  if (!permission) {
    return <View className="flex-1 bg-white" />;
  }

  if (!permission.granted) {
    return (
      <View className="flex-1 bg-[#F8FAFC] items-center justify-center px-8">
        <View className="w-20 h-20 rounded-3xl bg-[#EFF6FF] items-center justify-center mb-5 border border-[#DBEAFE]">
          <Camera size={36} color="#2563EB" />
        </View>
        <Text className="text-2xl font-black text-[#0F172A] text-center mb-2">
          Camera Access Needed
        </Text>
        <Text className="text-sm text-[#64748B] text-center mb-8 leading-6 max-w-[90%]">
          Camera permission is required to scan physics diagrams from your textbook and convert them into interactive 3D models.
        </Text>
        <PrimaryButton
          title="Grant Permission"
          onPress={requestPermission}
          className="w-full mb-3 shadow-md"
        />
        <Pressable onPress={() => router.back()} className="py-2.5">
          <Text className="text-sm text-[#64748B] font-bold">Go Back</Text>
        </Pressable>
      </View>
    );
  }

  return (
    <View className="flex-1 bg-black">
      {isFocused && <StatusBar style="light" />}
      {isFocused && (
        <CameraView
          ref={cameraRef}
          style={StyleSheet.absoluteFill}
          enableTorch={flashMode === 'on'}
          facing="back"
          onCameraReady={() => setCameraReady(true)}
          onMountError={(event) => {
            setCameraReady(false);
            setFlashMode('off');
            Alert.alert('Camera unavailable', event.message || 'The camera could not start on this device.');
          }}
        />
      )}
      {isFocused && (
        <ScanOverlay
            onBack={() => {
              if (router.canGoBack()) {
                router.back();
              } else {
                router.replace('/(tabs)');
              }
            }}
            onCapture={handleCapture}
            onGallery={handleGallery}
            onTips={() => setShowTips(true)}
            flashMode={flashMode}
            torchReady={cameraReady}
            captureDisabled={!cameraReady || capturing}
            onToggleFlash={() => {
              if (cameraReady) setFlashMode((prev) => (prev === 'on' ? 'off' : 'on'));
            }}
        />
      )}

      {/* Light Theme Tips Modal */}
      <Modal
        visible={showTips}
        transparent
        animationType="fade"
        onRequestClose={() => setShowTips(false)}
      >
        <View className="flex-1 bg-black/40 items-center justify-center px-6">
          <View className="bg-white rounded-3xl p-6 w-full max-w-sm border border-[#E2E8F0] shadow-2xl">
            <View className="w-12 h-12 rounded-2xl bg-[#EFF6FF] items-center justify-center mb-3 border border-[#DBEAFE]">
              <Sparkles size={24} color="#2563EB" />
            </View>
            <Text className="text-lg font-black text-[#0F172A] mb-2">Scanning Tips</Text>
            <Text className="text-xs text-[#475569] leading-5 mb-5">
              • Ensure good lighting on the diagram page.{'\n'}
              • Keep your device parallel to the textbook.{'\n'}
              • Center the diagram within the blue viewfinder brackets.
            </Text>
            <PrimaryButton
              title="Got It"
              onPress={() => setShowTips(false)}
              className="w-full"
            />
          </View>
        </View>
      </Modal>

    </View>
  );
};

export default ScannerScreen;
