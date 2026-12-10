import { router, useLocalSearchParams } from 'expo-router';
import React, { useEffect, useState, useCallback, useRef } from 'react';
import { Image, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AppHeader } from '../components/AppHeader';
import { DetectionLoader } from '../components/DetectionLoader';
import { scannerService, DetectedDiagramData } from '../services/scannerService';

import { useLearningAccount } from '../services/learningService';

type ScanParams = { imageUri?: string; topicId?: string; scanId?: string };

export const DetectionScreen: React.FC = () => {
  const params = useLocalSearchParams<ScanParams>();
  // A new scan gets fresh UI state; late results belong to the old session.
  return <DetectionSession key={JSON.stringify([params.scanId, params.imageUri, params.topicId])} params={params} />;
};

function DetectionSession({ params }: { params: ScanParams }) {
  const { record } = useLearningAccount();

  const [status, setStatus] = useState<'scanning' | 'success' | 'error'>('scanning');
  const [progress, setProgress] = useState(20);
  const [detectedData, setDetectedData] = useState<DetectedDiagramData | null>(null);
  const [errorMessage, setErrorMessage] = useState('');
  const activeScanRef = useRef<string>('');
  const requestVersionRef = useRef<object | null>(null);
  const requestAbortRef = useRef<AbortController | null>(null);
  const tickerRef = useRef<ReturnType<typeof setInterval> | null>(null);

  const executeScan = useCallback(() => {
    requestAbortRef.current?.abort();
    const requestAbort = new AbortController();
    requestAbortRef.current = requestAbort;
    const requestVersion = {};
    requestVersionRef.current = requestVersion;
    if (tickerRef.current !== null) clearInterval(tickerRef.current);
    const scanId = `scan_${Date.now()}`;
    activeScanRef.current = scanId;
    // Ease toward 90% while the AI works: always moving, slowing down, never claiming to be done.
    const ticker = setInterval(() => {
      setProgress((prev) => prev + (90 - prev) * 0.08);
    }, 300);
    tickerRef.current = ticker;

    return scannerService.scanDiagram(params.imageUri, {
      forcedTopicId: params.topicId,
      signal: requestAbort.signal,
    }).then(result => {
      // Ignore stale scan result if a new scan was started
      if (requestVersionRef.current !== requestVersion) {
        clearInterval(ticker);
        return;
      }

      clearInterval(ticker);

      if (result.success) {
        setProgress(100);
        setDetectedData(result.data);
        // Let the bar visibly fill before switching to the result.
        setTimeout(() => {
          if (requestVersionRef.current === requestVersion) setStatus('success');
        }, 450);
      } else {
        setStatus('error');
        setErrorMessage(result.error);
      }
    }).catch((err: unknown) => {
      clearInterval(ticker);
      if (requestVersionRef.current !== requestVersion) return;
      setStatus('error');
      setErrorMessage(err instanceof Error ? err.message : 'Diagram analysis failed. Please try again.');
    });
  }, [params.imageUri, params.topicId]);

  useEffect(() => {
    void executeScan();
    return () => {
      requestAbortRef.current?.abort();
      requestVersionRef.current = null;
      activeScanRef.current = '';
      if (tickerRef.current !== null) clearInterval(tickerRef.current);
    };
  }, [executeScan]);

  const handleComplete = () => {
    if (!detectedData) return;
    if (detectedData.has3DModel) {
      void record({ kind: 'scan', target: detectedData.diagramId }, params.scanId || activeScanRef.current)
        .catch(error => console.warn('Scan progress could not be saved', error));
    }
    router.replace({
      pathname: '/diagram-detail',
      params: {
        topicId: detectedData.diagramId,
        diagramId: detectedData.diagramId,
        imageUri: params.imageUri || '',
        scanId: activeScanRef.current,
      },
    });
  };

  const handleRetry = () => {
    setStatus('scanning');
    setProgress(20);
    setErrorMessage('');
    void executeScan();
  };

  const handleCancel = () => {
    if (router.canGoBack()) {
      router.back();
    } else {
      router.replace('/scanner');
    }
  };

  return (
    <SafeAreaView className="flex-1 bg-[#F8FAFC] justify-between">
      {/* Background preview image or light overlay */}
      {params.imageUri && params.imageUri !== 'gallery_sample' ? (
        <Image
          source={{ uri: params.imageUri }}
          style={StyleSheet.absoluteFill}
          blurRadius={20}
          resizeMode="cover"
        />
      ) : null}

      {/* Light translucent overlay backdrop */}
      <View
        style={[
          StyleSheet.absoluteFill,
          { backgroundColor: 'rgba(248, 250, 252, 0.92)' },
        ]}
      />

      {/* Header */}
      <AppHeader
        title="Diagram Analysis"
        textColor="#0F172A"
        onBack={handleCancel}
      />

      {/* Center Detection Loader with Real State Management */}
      <View className="flex-1 items-center justify-center">
        <DetectionLoader
          status={status}
          detectedName={detectedData?.name}
          confidence={detectedData?.confidence}
          has3DModel={detectedData?.has3DModel}
          errorMessage={errorMessage}
          progress={progress}
          onComplete={handleComplete}
          onRetry={handleRetry}
          onCancel={handleCancel}
        />
      </View>

      {/* Bottom spacer */}
      <View className="h-10" />
    </SafeAreaView>
  );
};

export default DetectionScreen;
