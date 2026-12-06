import React, { useState } from 'react';
import { View, StyleSheet, Modal, StatusBar, Platform, useWindowDimensions } from 'react-native';
import { ThreeDViewer } from '../ThreeDViewer';
import { VIEWER_TOKENS } from './tokens';

interface Interactive3DViewerProps {
  modelPath: any;
  diagramId?: string;
  has3DModel?: boolean;
  autoRotate?: boolean;
  onToggleAutoRotate?: () => void;
  showAnnotations?: boolean;
  animationMode?: boolean;
  onAnimationModeExit?: () => void;
  onScanAnother?: () => void;
  style?: object;
}

export const Interactive3DViewer: React.FC<Interactive3DViewerProps> = ({
  modelPath,
  diagramId = 'micrometer',
  has3DModel = true,
  autoRotate = false,
  onToggleAutoRotate,
  showAnnotations = true,
  animationMode = false,
  onAnimationModeExit,
  onScanAnother,
  style,
}) => {
  const [fullscreen, setFullscreen] = useState(false);
  const { width } = useWindowDimensions();
  const desktopWeb = Platform.OS === 'web' && width >= 768;
  const renderViewer = (fullscreenView: boolean) => (
    <ThreeDViewer
      modelPath={modelPath}
      diagramId={diagramId}
      has3DModel={has3DModel}
      autoRotate={autoRotate}
      onToggleAutoRotate={onToggleAutoRotate}
      showAnnotations={showAnnotations}
      showControlsHint={false}
      animationMode={animationMode || fullscreenView}
      onAnimationModeExit={onAnimationModeExit}
      onScanAnother={onScanAnother}
      isFullscreen={fullscreenView}
      onToggleFullscreen={() => setFullscreen(!fullscreenView)}
      style={styles.innerViewer}
    />
  );

  return (
    <>
      <View style={[styles.container, desktopWeb && styles.desktopContainer, style]}>
        {!fullscreen && renderViewer(false)}
      </View>
      <Modal
        visible={fullscreen}
        animationType="fade"
        presentationStyle="fullScreen"
        hardwareAccelerated
        onRequestClose={() => setFullscreen(false)}
      >
        <View style={styles.fullscreenContainer}>
          <StatusBar hidden />
          {fullscreen && renderViewer(true)}
        </View>
      </Modal>
    </>
  );
};

const styles = StyleSheet.create({
  container: {
    marginHorizontal: VIEWER_TOKENS.spacing.lg,
    marginTop: VIEWER_TOKENS.spacing.sm,
    height: 320,
    borderRadius: VIEWER_TOKENS.radius.xl,
    overflow: 'hidden',
    backgroundColor: '#031024',
    borderWidth: 1.5,
    borderColor: VIEWER_TOKENS.colors.border,
    shadowColor: VIEWER_TOKENS.colors.primaryBlue,
    shadowOffset: { width: 0, height: 4 },
    shadowOpacity: 0.25,
    shadowRadius: 10,
    elevation: 5,
  },
  desktopContainer: {
    height: 480,
  },
  innerViewer: {
    flex: 1,
    backgroundColor: '#031024',
  },
  fullscreenContainer: {
    flex: 1,
    backgroundColor: '#031024',
  },
});

export default Interactive3DViewer;
