import { router, useLocalSearchParams } from 'expo-router';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { StatusBar } from 'expo-status-bar';
import { useEffect, useState } from 'react';
import { Image, Modal, Pressable, ScrollView, Text, TextInput, useWindowDimensions, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import Svg, { Path } from 'react-native-svg';
import { ArrowLeft, ArrowRight, Bookmark, BookOpen, Box, Calculator, CheckCircle2, ChevronDown, FileText, FlaskConical, GraduationCap, Lightbulb, Settings2, Sparkles, Star, Target } from 'lucide-react-native';
import { AppHeader } from '../src/components/AppHeader';
import { PracticalAssessment } from '../src/components/PracticalAssessment';
import { PracticalHeroCard } from '../src/components/PracticalHeroCard';
import { class10Labs, class10PracticalId, type Class10Lab } from '../src/data/class10Labs';
import { class10ModelPreviews, class10PageImages } from '../src/data/class10Images';
import { type PracticalEvent } from '../src/data/practicalProgress';
import { useClass10Progress } from '../src/data/useClass10Progress';
import { UnityBridge } from '../src/unity/UnityBridge';

const tabs = [
  { id: 'learn', label: 'Learn', Icon: BookOpen },
  { id: 'ar', label: 'Explore in AR', Icon: Box },
  { id: 'practice', label: 'Practice', Icon: CheckCircle2 },
] as const;
type Tab = (typeof tabs)[number]['id'];

function LearnCard({ title, Icon, children, tone }: { title: string; Icon: typeof BookOpen; children: React.ReactNode; tone?: 'tip' }) {
  const [expanded, setExpanded] = useState(true);
  return (
    <View className={'border border-[#DBE6FA] rounded-[20px] p-4 gap-2.5 shadow-sm ' + (tone ? 'bg-[#E8F0FF]' : 'bg-white')}>
      <Pressable accessibilityRole="button" accessibilityState={{ expanded }} className="flex-row items-center gap-3" onPress={() => setExpanded(value => !value)}>
        <Icon size={24} color={tone ? '#EFA92C' : '#2563EB'} />
        <Text className="flex-1 text-base font-extrabold text-[#14213D]">{title}</Text>
        <ChevronDown size={16} color="#64748B" />
      </Pressable>
      {expanded && <View className="gap-2">{children}</View>}
    </View>
  );
}

function NumberedLines({ lines }: { lines: string[] }) {
  return lines.map((line, index) => (
    <View key={index} className="flex-row gap-2 items-start">
      <Text className="rounded-full bg-[#2563EB] w-6 h-6 text-center leading-6 font-bold text-white">{index + 1}</Text>
      <Text className="flex-1 text-[#475569]">{line}</Text>
    </View>
  ));
}

function Experiment({ lab }: { lab: Class10Lab }) {
  const id = class10PracticalId(lab.number);
  const { width } = useWindowDimensions();
  const frameWidth = Math.min(width, 430);
  const scale = frameWidth / 390;
  const heroInset = Math.round(6 * scale);
  const headerButton = Math.round(49 * scale);
  const [activeTab, setActiveTab] = useState<Tab>('learn');
  const [arBusy, setArBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [imagePage, setImagePage] = useState<number | null>(null);
  const [modelFull, setModelFull] = useState(false);
  const [inputs, setInputs] = useState(() => lab.readings.map(() => ''));
  const [observationNotes, setObservationNotes] = useState(() => lab.observations.map(() => ''));
  const [results, setResults] = useState<[string, number, string][]>([]);
  const [error, setError] = useState('');
  const { userId, state: progress, save } = useClass10Progress(lab.number);
  const observationKey = userId ? '@phyxara_class10_observations:' + userId + ':' + lab.number : null;
  useEffect(() => {
    if (!observationKey) return;
    let active = true;
    AsyncStorage.getItem(observationKey).then(raw => {
      if (!active || !raw) return;
      const saved = JSON.parse(raw) as unknown;
      if (Array.isArray(saved) && saved.length === lab.observations.length && saved.every(item => typeof item === 'string'))
        setObservationNotes(saved);
    }).catch(() => setNotice('Saved readings could not be loaded on this device.'));
    return () => { active = false; };
  }, [observationKey, lab.observations.length]);
  const updateObservation = (index: number, value: string) => {
    const next = observationNotes.map((item, itemIndex) => itemIndex === index ? value : item);
    setObservationNotes(next);
    if (observationKey) void AsyncStorage.setItem(observationKey, JSON.stringify(next))
      .catch(() => setNotice('Reading could not be saved on this device.'));
  };
  const pages = lab.pages.split('–').map(Number);
  const update = (event: PracticalEvent) => {
    void save(event).catch(() => setNotice('Could not save progress. Please try again.'));
  };
  const openAR = async () => {
    if (!lab.target || arBusy) return;
    setArBusy(true);
    setNotice('');
    try {
      const result = await UnityBridge.open('ar', lab.target);
      if (!result.ok) {
        setNotice(result.reason === 'camera_denied' ? 'Camera permission is required for AR. The model image is available below.'
          : result.reason === 'busy' ? 'AR is already opening.' : 'AR is unavailable on this device.');
      }
    } catch {
      setNotice('AR could not open. The model image is available below.');
    } finally {
      setArBusy(false);
    }
  };
  const calculate = () => {
    if (!lab.calculate) return;
    try {
      const values = inputs.map(value => value.trim() ? Number(value) : NaN);
      if (values.some(value => !Number.isFinite(value))) throw new Error('Enter every measured reading first.');
      const next = lab.calculate(values);
      if (next.some(([, value]) => !Number.isFinite(value))) throw new Error('Check the readings and try again.');
      setResults(next);
      setError('');
      update({ kind: 'calculation' });
    } catch (failure) {
      setResults([]);
      setError(failure instanceof Error ? failure.message : 'Check the readings.');
    }
  };
  const completed = Number(progress.learned) + Number(progress.viewed) + Number(Boolean(lab.calculate && progress.calculated)) + Number(progress.attempts.length > 0);
  const total = lab.calculate ? 4 : 3;
  const modelPreview = class10ModelPreviews[lab.number];
  return (
    <SafeAreaView className="flex-1 bg-[#EEF3FD]" edges={['top', 'left', 'right', 'bottom']}>
      <StatusBar style="dark" />
      <View className="self-center flex-row items-center justify-between" style={{ width: frameWidth, paddingHorizontal: heroInset + 5 * scale, height: 70 * scale }}>
        <Pressable accessibilityRole="button" accessibilityLabel="Go back" className="rounded-full bg-[#F9FBFF] border border-[#D5E1F8] items-center justify-center" style={{ width: headerButton, height: headerButton }}
          onPress={() => router.canGoBack() ? router.back() : router.replace('/library')}><ArrowLeft size={23 * scale} color="#101B48" /></Pressable>
        <Text accessibilityRole="header" className="font-black text-[#101B48]" style={{ fontSize: 22 * scale }}>Practical {lab.number}</Text>
        <Pressable accessibilityRole="button" accessibilityLabel={progress.bookmarked ? 'Remove bookmark' : 'Bookmark practical'} accessibilityState={{ selected: progress.bookmarked }}
          onPress={() => update({ kind: 'bookmark', bookmarked: !progress.bookmarked })} className="items-center justify-center" style={{ width: headerButton, height: headerButton }}>
          {progress.bookmarked ? <Bookmark size={24} color="#1754E9" fill="#BAD2FF" /> : <GraduationCap size={32 * scale} color="#1754E9" fill="#2B6DFA" />}
        </Pressable>
      </View>
      <Svg width="100%" height={76} viewBox="0 0 390 76" preserveAspectRatio="none" pointerEvents="none" style={{ position: 'absolute', bottom: 0, alignSelf: 'center', maxWidth: 430 }}>
        <Path d="M0 68 Q75 28 146 58 T290 46 Q340 15 390 33 V76 H0Z" fill="#DDE8FD" />
        <Path d="M192 76 Q263 74 300 39 T390 17 V76Z" fill="#BDD6FB" />
        <Path d="M287 76 Q337 56 390 22 V76Z" fill="#72ABFB" />
      </Svg>
      <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={{ paddingHorizontal: 16, paddingBottom: 36, gap: 14, maxWidth: 430, width: '100%', alignSelf: 'center' }}>
        <PracticalHeroCard number={lab.number} title={lab.title} model="" pages={lab.pages} frameWidth={frameWidth}
          classLevel={10} artSource={modelPreview} onOpenManual={() => setImagePage(pages[0])} />
        <View accessibilityRole="tablist" className="flex-row bg-[#EFF6FF] p-1 rounded-2xl border border-[#E2E8F0]">
          {tabs.map(tab => {
            const selected = activeTab === tab.id;
            return <Pressable key={tab.id} accessibilityRole="tab" accessibilityState={{ selected }} className="min-h-11 flex-row items-center justify-center gap-1 rounded-2xl"
              style={{ flex: tab.id === 'ar' ? 1.37 : 1, backgroundColor: selected ? '#1958ED' : 'transparent', elevation: selected ? 2 : 0 }}
              onPress={() => {
                if (tab.id === 'ar' && lab.target) {
                  if (userId && !progress.viewed) update({ kind: 'view' });
                  void openAR();
                  return;
                }
                setActiveTab(tab.id);
              }}>
              <tab.Icon size={width <= 340 ? 14 : 18} color={selected ? '#FFFFFF' : '#14213D'} />
              <Text numberOfLines={1} className={'text-[11px] font-bold ' + (selected ? 'text-white' : 'text-[#475569]')}>{tab.label}</Text>
            </Pressable>;
          })}
        </View>
        {!!notice && <Text accessibilityLiveRegion="polite" className="text-[#475569]">{notice}</Text>}
        {activeTab === 'learn' && <>
          <LearnCard title="Apparatus" Icon={FlaskConical}><Text className="text-[#475569]">{lab.apparatus}</Text></LearnCard>
          <LearnCard title="Method" Icon={Settings2}><NumberedLines lines={lab.steps} /></LearnCard>
          <LearnCard title="Formula" Icon={Calculator}><Text selectable className="bg-[#E5EFFF] rounded-xl border border-dashed border-[#B6CEF8] p-3 text-[#142A65] font-semibold">{lab.formula}</Text></LearnCard>
          <LearnCard title="Quick Tip" Icon={Lightbulb} tone="tip">{lab.precautions.map((item, index) => <Text key={index} className="text-[#475569]">• {item}</Text>)}</LearnCard>
          <LearnCard title="Objective" Icon={Target}><Text className="text-[#475569]">{lab.aim}</Text><NumberedLines lines={lab.objectives} /></LearnCard>
          <LearnCard title="Theory" Icon={BookOpen}><Text className="text-[#475569]">{lab.theory}</Text></LearnCard>
          <LearnCard title="Observation table" Icon={FileText}>
            <Text className="text-xs text-[#64748B]">Enter your own readings in Practice; the journal leaves measurement cells blank.</Text>
            {lab.observations.map(item => <Text key={item} className="text-[#475569] border-b border-[#E2E8F0] pb-2">• {item}</Text>)}
            <Pressable accessibilityRole="button" onPress={() => setImagePage(lab.diagramPage)}><Image source={class10PageImages[lab.diagramPage]} resizeMode="contain" style={{ width: '100%', height: 270 }} /><Text className="text-center text-[#1754E9] font-semibold">Open PDF page {lab.diagramPage}</Text></Pressable>
            <View className="flex-row flex-wrap gap-2">{Array.from({ length: pages[1] - pages[0] + 1 }, (_, index) => pages[0] + index).map(page => <Pressable key={page} accessibilityRole="button" onPress={() => setImagePage(page)} className="rounded-lg bg-[#E8F0FF] px-3 py-2"><Text className="text-[#1754E9] font-bold">Page {page}</Text></Pressable>)}</View>
          </LearnCard>
          <LearnCard title="Worked result" Icon={CheckCircle2}><Text className="text-[#475569]">{lab.result}</Text></LearnCard>
          <Pressable accessibilityRole="button" disabled={progress.learned} onPress={() => update({ kind: 'learn' })} className="rounded-xl bg-[#2563EB] p-3"><Text className="text-center font-bold text-white">{progress.learned ? 'Learn completed' : 'Mark Learn complete'}</Text></Pressable>
          <Text className="text-xs text-[#475569] text-center">{completed} of {total} sections completed</Text>
        </>}
        {activeTab === 'ar' && <>
          <View className="rounded-2xl overflow-hidden bg-[#102448]">
            <Pressable accessibilityRole="button" accessibilityLabel="Open full-screen model image" onPress={() => setModelFull(true)}>
              <Image source={modelPreview} resizeMode="contain" style={{ width: '100%', height: 270 }} />
            </Pressable>
            <View pointerEvents="none" className="absolute inset-3">
              {[[0, 0], [0, 1], [1, 0], [1, 1]].map(([bottom, right]) => (
                <View key={bottom + ':' + right} style={{ position: 'absolute', width: 21, height: 21, borderColor: '#48CDFF', borderRadius: 5,
                  ...(bottom ? { bottom: 0, borderBottomWidth: 2 } : { top: 0, borderTopWidth: 2 }),
                  ...(right ? { right: 0, borderRightWidth: 2 } : { left: 0, borderLeftWidth: 2 }) }} />
              ))}
            </View>
            <View className="absolute right-3 top-3 flex-row items-center gap-1.5 bg-[#132243] rounded-full px-3 py-1.5 border border-[#53A9FF]" pointerEvents="none">
              <Box size={17} color="#FFFFFF" /><Text className="font-bold text-white">AR</Text>
            </View>
            <Pressable accessibilityRole="button" disabled={arBusy} onPress={() => void openAR()}
              className="absolute bottom-7 self-center rounded-full bg-[#152448] px-5 py-2.5 border border-[#6183B2]">
              <Text className="font-bold text-white">{arBusy ? 'Opening…' : 'Tap to Start AR'}</Text>
            </Pressable>
          </View>
          <Pressable accessibilityRole="button" accessibilityLabel="Open interactive 3D model" onPress={() => router.push({ pathname: '/diagram-detail', params: { topicId: String(id) } })}
            className="bg-[#E8F0FF] rounded-2xl p-4 border border-[#C9DAFA] flex-row items-center gap-3">
            <Sparkles size={25} color="#1859EB" />
            <View className="flex-1 gap-1"><Text className="font-extrabold text-[#1754E9]">Experience 3D</Text>
              <Text className="text-xs leading-5 text-[#101B48]">Rotate the apparatus and play its physics animation.</Text>
            </View>
            <View className="w-9 h-9 rounded-full bg-[#1754E9] items-center justify-center"><ArrowRight size={19} color="white" /></View>
          </Pressable>
          <LearnCard title="Features" Icon={Star}>
            {['Apparatus image', 'Equipment Guide', 'Interactive Learning'].map(feature => <View key={feature} className="flex-row gap-2 items-center">
              <CheckCircle2 size={17} color="#16A34A" /><Text className="text-[#101B48]">{feature}</Text>
            </View>)}
            <Text className="text-xs text-[#475569]">{lab.apparatus}</Text>
          </LearnCard>
        </>}
        <View style={activeTab === 'practice' ? undefined : { display: 'none' }}>
          <PracticalAssessment number={id} history={progress.attempts} save={save} onReview={() => setActiveTab('learn')} />
        </View>
        {activeTab === 'practice' && <>
          <LearnCard title="Observations and readings" Icon={FileText}>
            <Text className="text-xs text-[#64748B]">Record your measured readings here. They are saved on this device.</Text>
            {lab.observations.map((item, index) => <View key={item} className="gap-1">
              <Text className="text-sm font-semibold text-[#334155]">{item}</Text>
              <TextInput accessibilityLabel={item} value={observationNotes[index]}
                onChangeText={value => updateObservation(index, value)}
                multiline className="rounded-xl border border-[#CBD5E1] px-3 py-2 text-[#0F172A]" />
            </View>)}
          </LearnCard>
          {lab.calculate ? <View className="rounded-2xl bg-white p-4 gap-3 border border-[#DCE7FA]">
            <Text className="text-lg font-bold text-[#0F172A]">Calculation</Text>
            <Text selectable className="text-[#2563EB]">{lab.formula}</Text>
            <Text className="text-xs text-[#475569]">Use your own measured readings from the journal.</Text>
            {lab.readings.map(([label, unit], index) => <View key={label} className="gap-1">
              <Text className="text-sm font-semibold text-[#334155]">{label}{unit ? ' (' + unit + ')' : ''}</Text>
              <TextInput accessibilityLabel={label} keyboardType="numbers-and-punctuation" value={inputs[index]} className="rounded-xl border border-[#CBD5E1] px-3 py-2 text-[#0F172A]" onChangeText={value => { setInputs(previous => previous.map((input, i) => i === index ? value : input)); setResults([]); setError(''); }} />
            </View>)}
            <Pressable accessibilityRole="button" onPress={calculate} className="bg-[#2563EB] rounded-xl p-3"><Text className="text-center font-bold text-white">Calculate</Text></Pressable>
            {!!error && <Text accessibilityLiveRegion="polite" className="text-[#B91C1C]">{error}</Text>}
            {results.map(([label, value, unit]) => <Text key={label} selectable className="font-bold text-[#0F172A]">{label} = {Number(value.toPrecision(6))} {unit}</Text>)}
          </View> : <LearnCard title="Result" Icon={CheckCircle2}><Text className="text-[#475569]">{lab.result}</Text></LearnCard>}
        </>}
      </ScrollView>
      <Modal visible={imagePage !== null || modelFull} onRequestClose={() => { setImagePage(null); setModelFull(false); }} animationType="fade">
        <SafeAreaView className="flex-1 bg-[#0D2444] justify-center p-4 gap-4">
          <Image source={modelFull ? modelPreview : class10PageImages[imagePage ?? lab.diagramPage]} resizeMode="contain" style={{ flex: 1, width: '100%' }} />
          <Pressable accessibilityRole="button" onPress={() => { setImagePage(null); setModelFull(false); }} className="rounded-xl bg-white p-3"><Text className="text-center font-bold text-[#2563EB]">Close full screen</Text></Pressable>
        </SafeAreaView>
      </Modal>
    </SafeAreaView>
  );
}

export default function Class10PracticalRoute() {
  const { experiment } = useLocalSearchParams<{ experiment?: string }>();
  const number = Number(experiment);
  const lab = Number.isInteger(number) ? class10Labs[number - 1] : undefined;
  if (!lab) return <SafeAreaView><AppHeader title="Practical" /><Text>Experiment not found.</Text></SafeAreaView>;
  return <Experiment key={number} lab={lab} />;
}
