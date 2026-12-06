import React, { useState, useMemo, useCallback, useEffect } from 'react';
import {
  View,
  Text,
  StyleSheet,
  Pressable,
  Alert,
  ScrollView,
  StatusBar,
  Modal,
  Platform,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import {
  Eye,
  HelpCircle,
  CheckCircle2,
  Scan,
  Ruler,
} from 'lucide-react-native';
import { router, useIsFocused, useLocalSearchParams } from 'expo-router';
import { Camera } from 'expo-camera';

import {
  ViewerHeader,
  ViewerModeSelector,
  Interactive3DViewer,
  HowItWorksCard,
  MeasurementInfoGrid,
  AskAITutorButton,
  VIEWER_TOKENS,
} from '../components/viewer';

import { UnityBridge } from '../unity/UnityBridge';
import { scannerService } from '../services/scannerService';
import { class10Labs, class10PracticalId } from '../data/class10Labs';
import { getDiagramModelSource, hasRenderableDiagramModel } from '../data/diagramModelRegistry';

const CLASS9_EXPERIMENT_TARGETS = {
  'micrometer': 'exp3_micrometer',
  'vernier': 'exp_vernier_caliper',
  'inclined-plane': 'referencematerial_3',
  'free-fall': 'referencematerial_4',
  'limiting-friction': 'referencematerial_5',
  'principle-of-moments': 'referencematerial_7',
  'simple-pendulum': 'referencematerial_8',
  'helical-spring': 'referencematerial_9',
  'archimedes-principle': 'referencematerial_10',
  'syringe-density': 'referencematerial_11',
  'calorimeter': 'referencematerial_12',
  'heating-curve': 'referencematerial_13',
};

/**
 * Redesigned 3D Learning Viewer Screen
 * Matches Target UI Design (Reference Image 2)
 *
 * Implements:
 * - Header with Back, Title, Subtitle, Favorite, and Help
 * - 3-Option Segmented Control (3D Model / AR View / Animation)
 * - Large Interactive 3D Viewport with Perspective Grid, Floating Controls, and Cyan Annotations
 * - Integrated In-Viewport Animation Playback Panel
 * - How It Works Card with English/Urdu Toggle & 3 Numbered Steps
 * - 2x2 Measurement Information Specifications Grid
 * - Prominent "Ask AI Tutor" Action Button
 */
export const DiagramDetailScreen = ({ navigation = null, route = null } = {}) => {
  const searchParams = useLocalSearchParams?.() || {};
  const params = route?.params || searchParams || {};

  const rawTopicId = params.topicId || params.diagramId || '';
  // Fetch diagram metadata from scanner service
  const diagramData = useMemo(() => {
    return scannerService.getDiagramData(rawTopicId);
  }, [rawTopicId]);
  const class10Lab = class10Labs.find(lab => String(class10PracticalId(lab.number)) === diagramData?.diagramId) || null;

  const diagram = useMemo(() => {
    if (class10Lab) {
      const id = String(100 + class10Lab.number);
      return {
        id, experimentId: class10Lab.target, title: class10Lab.title,
        board: 'Class 10 • Sindh Textbook Board', chapter: `Practical ${class10Lab.number}`,
        has3DModel: Boolean(getDiagramModelSource(id)), modelSource: getDiagramModelSource(id),
        description: class10Lab.theory, formula: class10Lab.formula,
        components: class10Lab.apparatus.split(',').map(part => part.trim()),
        specifications: [
          { label: 'Practical', value: String(class10Lab.number) },
          { label: 'Journal pages', value: class10Lab.pages },
          { label: 'Diagram page', value: String(class10Lab.diagramPage) },
          { label: 'Target', value: class10Lab.target },
        ],
      };
    }
    if (!diagramData) {
      return {
        id: String(rawTopicId),
        experimentId: String(rawTopicId),
        title: 'Diagram unavailable',
        board: '', chapter: '', has3DModel: false, modelSource: null,
        description: 'No supported diagram matches this ID.', formula: '',
        components: [], specifications: [],
      };
    }

    const id = diagramData.diagramId;
    const modelSource = getDiagramModelSource(id);

    return {
      ...diagramData,
      id,
      has3DModel: hasRenderableDiagramModel(id),
      description: diagramData.principle || diagramData.description || '',
      experimentId: CLASS9_EXPERIMENT_TARGETS[id] || id,
      modelSource,
    };
  }, [diagramData, class10Lab, rawTopicId]);

  useEffect(() => {
    if (__DEV__) console.debug('[DiagramDetail] model resolution', {
      diagramId: diagram.id,
      classNumber: class10Lab ? 10 : 9,
      practicalId: class10Lab ? diagram.id : null,
      modelKey: diagram.has3DModel ? diagram.id : null,
      reason: diagram.modelSource ? 'bundled model matched'
        : diagram.has3DModel ? 'procedural apparatus matched' : 'no verified model',
    });
  }, [diagram, class10Lab]);

  // State Management
  const [activeMode, setActiveMode] = useState('3D'); // '3D' | 'AR' | 'Animation'
  const [autoRotate, setAutoRotate] = useState(false);
  const isScreenFocused = useIsFocused();
  const [isStarred, setIsStarred] = useState(false);
  const [animationMode, setAnimationMode] = useState(false);

  // Educational Help/Guide Modal
  const [showHelpModal, setShowHelpModal] = useState(false);
  const [showWebARModal, setShowWebARModal] = useState(false);

  // Unity Vuforia handles device initialization and reports its actual status.
  const triggerUnityAR = useCallback(async () => {
    try {
      const experimentId = diagram.experimentId || diagram.id;
      const result = await UnityBridge.open('ar', experimentId);

      if (result.ok) {
        setActiveMode('AR');
        setAnimationMode(false);
      } else {
        setActiveMode('3D');
        if (result.reason === 'camera_denied') {
          Alert.alert(
            'Camera Access Needed',
            'Camera permission is required to place the 3D model into your real room.',
            [
              { text: 'Stay in 3D Mode', style: 'cancel', onPress: () => setActiveMode('3D') },
              {
                text: 'Grant Permission',
                onPress: async () => {
                  await Camera.requestCameraPermissionsAsync();
                },
              },
            ]
          );
        } else if (result.reason === 'busy') {
          Alert.alert('AR is opening', 'Please wait for the current AR session to open.');
        } else if (result.reason === 'platform_unavailable') {
          Alert.alert('AR unavailable', 'The integrated Unity Vuforia view is available in the Android app.');
        }
      }
    } catch (err) {
      console.warn('[DiagramDetailScreen] Error opening Unity AR:', err);
      setActiveMode('3D');
      Alert.alert(
        'Unable to Start AR',
        'Could not start AR session. You can continue exploring in 3D Standard View.',
        [{ text: 'Continue in 3D', onPress: () => setActiveMode('3D') }]
      );
    }
  }, [diagram]);

  // Handle Mode Switch between 3D Model, AR View, and Animation
  const handleSelectMode = useCallback(
    async (mode) => {
      if (mode === '3D') {
        setActiveMode('3D');
        setAnimationMode(false);
        return;
      }

      if (mode === 'Animation') {
        setActiveMode('Animation');
        setAnimationMode(true);
        return;
      }

      if (mode === 'AR') {
        if (Platform.OS === 'web') {
          setShowWebARModal(true);
          return;
        }

        if (
          !['exp3_micrometer', 'exp_vernier_caliper'].includes(diagram.experimentId) &&
          !diagram.experimentId.startsWith('referencematerial_') &&
          !class10Lab
        ) {
          Alert.alert(
            'AR Target Unavailable',
            'This diagram does not have a matching Vuforia image target in the current Unity build.',
            [{ text: 'OK' }]
          );
          return;
        }

        // The bridge requests camera permission and opens the Unity Vuforia scene.
        triggerUnityAR();
      }
    },
    [diagram, class10Lab, triggerUnityAR]
  );

  // Back Navigation handler
  const handleBack = () => {
    if (animationMode && activeMode === 'Animation') {
      setActiveMode('3D');
      setAnimationMode(false);
      return;
    }
    if (navigation?.goBack && navigation.canGoBack?.()) {
      navigation.goBack();
    } else if (router?.canGoBack?.()) {
      router.back();
    } else {
      router?.replace?.('/(tabs)');
    }
  };

  const handleToggleFavorite = () => {
    setIsStarred((prev) => {
      const next = !prev;
      Alert.alert(
        next ? 'Saved to Favorites' : 'Removed from Favorites',
        `${diagram.title} has been ${next ? 'added to' : 'removed from'} your library.`
      );
      return next;
    });
  };

  const handleAskAITutor = () => {
    router.push({
      pathname: '/ai-tutor',
      params: {
        initialQuestion: class10Lab
          ? `Explain the principle, procedure, and formula for ${diagram.title} in Sindh Board Class 10 Physics.`
          : diagram.id === 'micrometer'
            ? `Explain how the ${diagram.title} operates, how to calculate its least count, and how to read the scale in Sindh Board Physics.`
            : `Explain the principle and formula for ${diagram.title} in Sindh Board Physics.`,
        topicId: diagram.id,
        topicName: diagram.title,
      },
    });
  };

  return (
    <SafeAreaView style={styles.safeArea} edges={['top', 'left', 'right']}>
      <StatusBar barStyle="light-content" backgroundColor={VIEWER_TOKENS.colors.mainBg} />

      {/* A. Header */}
      <ViewerHeader
        title={diagram.title}
        subtitle={diagram.board || 'Class 9 • Sindh Textbook Board'}
        isStarred={isStarred}
        onBack={handleBack}
        onToggleFavorite={handleToggleFavorite}
        onHelp={() => setShowHelpModal(true)}
      />

      {/* B. Viewer Mode Selector Segmented Tabs */}
      <ViewerModeSelector
        activeMode={activeMode}
        onSelectMode={handleSelectMode}
      />

      {/* Clean Vertically Scrollable Screen Layout */}
      <ScrollView
        style={styles.scrollView}
        contentContainerStyle={styles.scrollContent}
        showsVerticalScrollIndicator={false}
      >
        {/* C & D. Interactive 3D Viewer with Floating & Animation Controls */}
        {isScreenFocused ? (
          <Interactive3DViewer
            key={diagram.id}
            modelPath={diagram.modelSource}
            diagramId={diagram.id}
            has3DModel={diagram.has3DModel}
            autoRotate={autoRotate}
            onToggleAutoRotate={() => setAutoRotate((prev) => !prev)}
            showAnnotations={true}
            animationMode={activeMode === 'Animation'}
            onAnimationModeExit={() => {
              setAnimationMode(false);
              setActiveMode('3D');
            }}
            onScanAnother={() => router.replace('/scanner')}
          />
        ) : (
          <View style={styles.placeholderContainer}>
            <Eye size={36} color="#64748B" />
            <Text style={styles.placeholderText}>
              {activeMode === 'AR' ? 'Launching Unity AR Mode...' : '3D Engine Parked'}
            </Text>
          </View>
        )}

        {/* E. How It Works Section with EN/Urdu Toggle & 3 Steps */}
        <HowItWorksCard
          customExplanationEn={diagram.id === 'micrometer' ? undefined : diagram.description}
          customStepTitles={class10Lab?.steps?.slice(0, 3) || (diagram.id === 'micrometer' ? undefined : [])}
        />

        {/* F. Measurement Information Section 2x2 Grid */}
        <MeasurementInfoGrid
          title={class10Lab ? 'Practical Information' : diagram.id === 'micrometer' ? undefined : 'Diagram Information'}
          subtitle={class10Lab ? class10Lab.title : diagram.id === 'micrometer' ? undefined : diagram.title}
          customSpecs={class10Lab ? [
            { id: 'practical', title: 'Practical', value: String(class10Lab.number), description: 'Class 10 practical number', icon: Ruler },
            { id: 'pages', title: 'Journal pages', value: class10Lab.pages, description: 'Printed practical journal', icon: Ruler },
            { id: 'diagram', title: 'Diagram page', value: String(class10Lab.diagramPage), description: 'Reference image page', icon: Ruler },
            { id: 'class', title: 'Class', value: '10', description: 'Sindh Board Physics', icon: Ruler },
          ] : diagram.id === 'micrometer' ? undefined : diagram.specifications?.slice(0, 4).map((spec, index) => ({
            id: String(index), title: spec.label, value: spec.value, description: diagram.title, icon: Ruler,
          }))}
        />

        {/* G. Ask AI Tutor Prominent Bottom Action */}
        <AskAITutorButton
          topicName={diagram.title}
          onPress={handleAskAITutor}
          style={styles.aiTutorContainer}
        />
      </ScrollView>

      {/* Educational Guide & Help Modal */}
      <Modal
        visible={showHelpModal}
        transparent
        animationType="fade"
        onRequestClose={() => setShowHelpModal(false)}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <View style={[styles.modalIconContainer, { backgroundColor: 'rgba(32, 200, 255, 0.15)' }]}>
              <HelpCircle size={30} color={VIEWER_TOKENS.colors.cyanAccent} />
            </View>

            <Text style={styles.modalTitle}>Student Quick Guide</Text>

            <View style={styles.guideItem}>
              <Text style={styles.guideHeading}>🔬 3D Exploration</Text>
              <Text style={styles.guideText}>
                {diagram.id === 'micrometer' ? 'Drag with one finger to rotate the micrometer, pinch with two fingers to zoom, or tap the 360° button.'
                  : 'Drag to rotate the available apparatus, pinch to zoom, or use the 360° button.'}
              </Text>
            </View>

            <View style={styles.guideItem}>
              <Text style={styles.guideHeading}>▶ Animation Playback</Text>
              <Text style={styles.guideText}>
                {diagram.id === 'micrometer' ? 'Press the play button or scrub the timeline slider to see the spindle advance and the thimble scale rotate.'
                  : 'If an animation is available, press play or scrub the timeline to follow this practical.'}
              </Text>
            </View>

            <View style={styles.guideItem}>
              <Text style={styles.guideHeading}>🌐 Bilingual Notes</Text>
              <Text style={styles.guideText}>
                {diagram.id === 'micrometer' ? 'Toggle between EN and Urdu in the &quot;How it works&quot; section for textbook-aligned explanations.'
                  : 'Read the practical principle and formula in the information below.'}
              </Text>
            </View>

            <Pressable
              onPress={() => setShowHelpModal(false)}
              style={styles.modalReturnButton}
            >
              <CheckCircle2 size={16} color="#FFFFFF" style={{ marginRight: 8 }} />
              <Text style={styles.modalReturnButtonText}>Got It, Continue Learning</Text>
            </Pressable>
          </View>
        </View>
      </Modal>

      <Modal
        visible={showWebARModal}
        transparent
        animationType="fade"
        onRequestClose={() => setShowWebARModal(false)}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <View style={[styles.modalIconContainer, { backgroundColor: 'rgba(32, 200, 255, 0.15)' }]}>
              <Scan size={30} color={VIEWER_TOKENS.colors.cyanAccent} />
            </View>
            <Text style={styles.modalTitle}>AR is available on Android</Text>
            <Text style={styles.modalBody}>
              PhyXara uses the phone camera and Unity Vuforia to recognize textbook diagrams. Open the Android app to use AR. You can explore this model in 3D here.
            </Text>
            <Pressable
              onPress={() => setShowWebARModal(false)}
              style={styles.modalReturnButton}
            >
              <Text style={styles.modalReturnButtonText}>Continue in 3D</Text>
            </Pressable>
          </View>
        </View>
      </Modal>
    </SafeAreaView>
  );
};

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: VIEWER_TOKENS.colors.mainBg,
  },
  scrollView: {
    flex: 1,
    backgroundColor: VIEWER_TOKENS.colors.mainBg,
  },
  scrollContent: {
    paddingBottom: 28,
  },
  placeholderContainer: {
    height: 320,
    marginHorizontal: VIEWER_TOKENS.spacing.lg,
    marginTop: VIEWER_TOKENS.spacing.sm,
    borderRadius: VIEWER_TOKENS.radius.xl,
    backgroundColor: '#031024',
    borderWidth: 1.5,
    borderColor: VIEWER_TOKENS.colors.border,
    alignItems: 'center',
    justifyContent: 'center',
  },
  placeholderText: {
    color: VIEWER_TOKENS.colors.secondaryText,
    fontSize: 13,
    marginTop: 8,
  },
  aiTutorContainer: {
    marginTop: VIEWER_TOKENS.spacing.lg,
    marginBottom: VIEWER_TOKENS.spacing.sm,
  },

  // Modal styles
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(2, 11, 28, 0.85)',
    justifyContent: 'center',
    alignItems: 'center',
    padding: 24,
  },
  modalContent: {
    width: '100%',
    maxWidth: 380,
    backgroundColor: VIEWER_TOKENS.colors.cardBg,
    borderRadius: VIEWER_TOKENS.radius.xl,
    padding: 24,
    alignItems: 'center',
    borderWidth: 1,
    borderColor: VIEWER_TOKENS.colors.border,
    shadowColor: '#000',
    shadowOffset: { width: 0, height: 8 },
    shadowOpacity: 0.4,
    shadowRadius: 16,
    elevation: 8,
  },
  modalIconContainer: {
    width: 60,
    height: 60,
    borderRadius: 30,
    backgroundColor: 'rgba(245, 158, 11, 0.12)',
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 16,
  },
  modalTitle: {
    fontSize: 18,
    fontWeight: '700',
    color: VIEWER_TOKENS.colors.primaryText,
    marginBottom: 12,
    textAlign: 'center',
  },
  modalBody: {
    fontSize: 13,
    lineHeight: 19,
    color: VIEWER_TOKENS.colors.secondaryText,
    textAlign: 'center',
    marginBottom: 10,
  },
  guideItem: {
    width: '100%',
    marginBottom: 14,
    backgroundColor: 'rgba(6, 24, 50, 0.6)',
    padding: 10,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: 'rgba(16, 60, 112, 0.4)',
  },
  guideHeading: {
    fontSize: 13,
    fontWeight: '700',
    color: VIEWER_TOKENS.colors.primaryText,
    marginBottom: 4,
  },
  guideText: {
    fontSize: 11.5,
    lineHeight: 16,
    color: VIEWER_TOKENS.colors.secondaryText,
  },
  modalReturnButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: VIEWER_TOKENS.colors.primaryBlue,
    paddingVertical: 12,
    paddingHorizontal: 20,
    borderRadius: VIEWER_TOKENS.radius.full,
    width: '100%',
    marginTop: 4,
  },
  modalReturnButtonText: {
    color: '#FFFFFF',
    fontWeight: '700',
    fontSize: 14,
  },
});

export default DiagramDetailScreen;
