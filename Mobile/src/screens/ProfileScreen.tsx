import { useAuth, useUser } from '@clerk/expo';
import { router } from 'expo-router';
import Constants from 'expo-constants';
import { LinearGradient } from 'expo-linear-gradient';
import AsyncStorage from '@react-native-async-storage/async-storage';
import * as ImagePicker from 'expo-image-picker';
import { Award, Bell, BookOpen, Camera, ChevronRight, CircleHelp, Flame, Info, LogOut, Pencil, ScanLine, Settings2, UserRound, Zap } from 'lucide-react-native';
import React, { useState } from 'react';
import { ActivityIndicator, Image, KeyboardAvoidingView, Modal, Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { BottomTabBar } from '../components/BottomTabBar';
import { AppHeader } from '../components/AppHeader';
import { PhyXaraLogo } from '../components/PhyXaraLogo';
import { Preferences, useLearningAccount, useLearningData, usePracticalOverview } from '../services/learningService';
import { isInternetAvailable, showInternetRequired } from '../services/connectivity';

const purple = '#0375f0', navy = '#172044', muted = '#858BA0', lavender = '#F3EEFF';
type Page = 'home' | 'edit' | 'settings' | 'help' | 'about';
const classes = ['Class 9', 'Class 10', 'Class 11', 'Class 12'];

function saveErrorMessage(error: unknown, field: 'name' | 'photo' | 'class') {
  const clerkError = error as { errors?: { message?: string }[]; status?: number };
  const detail = clerkError?.errors?.[0]?.message;
  if (detail) return `${field === 'name' ? 'Name' : 'Photo'} could not be saved: ${detail}`;
  if (field === 'class') return 'Class could not be saved. Check the learning server connection and try again.';
  if (field === 'name' && clerkError?.status === 422) return 'Name update was rejected by Clerk. Check the First and last name setting in Clerk Dashboard.';
  return `${field === 'name' ? 'Name' : 'Photo'} could not be saved. Please try again.`;
}

export function ProfileScreen() {
  const { user } = useUser();
  const { signOut } = useAuth();
  const practicalOverview = usePracticalOverview();
  const { data: preferences, failed, retry } = useLearningData<Preferences>('/me/preferences');
  const { userId, request } = useLearningAccount();
  const [page, setPage] = useState<Page>('home');
  const [name, setName] = useState('');
  const [selectedClass, setSelectedClass] = useState('Class 9');
  const [photo, setPhoto] = useState<ImagePicker.ImagePickerAsset>();
  const [busy, setBusy] = useState(false);
  const [logout, setLogout] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const fullName = user?.fullName || [user?.firstName, user?.lastName].filter(Boolean).join(' ') || 'Student';
  const email = user?.primaryEmailAddress?.emailAddress || 'Email not available';
  const initials = fullName.split(/\s+/).slice(0, 2).map(part => part[0]).join('').toUpperCase();
  const notice = (text: string, isError = false) => { setMessage(isError ? '' : text); setError(isError ? text : ''); };
  const open = (next: Page) => { notice(''); if (next === 'edit') { setName(fullName); setSelectedClass(preferences?.classLevel || 'Class 9'); } setPage(next); };
  const savePreferences = async (patch: Partial<Preferences>) => {
    if (!preferences || busy) return;
    if (!(await isInternetAvailable())) { showInternetRequired(() => { void savePreferences(patch); }); return; }
    setBusy(true); notice('');
    try { await request('/me/preferences', { method: 'PATCH', body: JSON.stringify(patch) }); retry(); notice('Settings saved.'); }
    catch { notice('Could not save settings. Check your connection and try again.', true); }
    finally { setBusy(false); }
  };
  const pickPhoto = async () => {
    const permission = await ImagePicker.requestMediaLibraryPermissionsAsync();
    if (!permission.granted) { notice('Photo access is needed to choose an image.', true); return; }
    const result = await ImagePicker.launchImageLibraryAsync({ mediaTypes: ['images'], allowsEditing: true, aspect: [1, 1], quality: 0.8 });
    if (!result.canceled) setPhoto(result.assets[0]);
  };
  const saveProfile = async () => {
    const trimmed = name.trim().replace(/\s+/g, ' ');
    if (trimmed.length < 2 || trimmed.length > 80) { notice('Enter a name between 2 and 80 characters.', true); return; }
    if (!preferences && selectedClass !== 'Class 9') { notice('Class settings are unavailable. Retry before saving.', true); return; }
    if (busy || !user) return;
    if (!(await isInternetAvailable())) { showInternetRequired(() => { void saveProfile(); }); return; }
    setBusy(true); notice('');
    let field: 'name' | 'photo' | 'class' = 'name';
    try {
      if (trimmed !== fullName) {
        const parts = trimmed.split(' ');
        await user.update({ firstName: parts.shift() || '', lastName: parts.join(' ') || undefined });
      }
      field = 'photo';
      if (photo) {
        const file = Platform.OS === 'web'
          ? photo.file ?? new File([await (await fetch(photo.uri)).blob()], photo.fileName || 'profile.jpg', { type: photo.mimeType || 'image/jpeg' })
          : photo.uri;
        await user.setProfileImage({ file });
        await user.reload();
        setPhoto(undefined);
      }
      field = 'class';
      if (preferences && selectedClass !== preferences.classLevel) await request('/me/preferences', { method: 'PATCH', body: JSON.stringify({ classLevel: selectedClass }) });
      retry(); notice('Profile saved.'); setPage('home');
    } catch (error) { retry(); notice(saveErrorMessage(error, field), true); }
    finally { setBusy(false); }
  };
  const doLogout = async () => {
    if (busy) return;
    setBusy(true); notice('');
    try { await signOut(); if (userId) { try { const keys = (await AsyncStorage.getAllKeys()).filter(key => key.startsWith('@phyxara_snapshot:' + userId + ':')); if (keys.length) await AsyncStorage.multiRemove(keys); } catch { /* The Clerk session is already closed. */ } } setLogout(false); router.replace('/login'); }
    catch { notice('Could not log out. Please try again.', true); }
    finally { setBusy(false); }
  };
  const row = (title: string, subtitle: string, Icon: typeof UserRound, onPress: () => void) =>
    <Pressable key={title} accessibilityRole="button" onPress={onPress} style={styles.row}>
      {({ pressed }) => (
        <View style={[styles.rowContent, pressed && styles.rowPressed]}>
          <View style={styles.rowIcon}><Icon size={19} color={purple} /></View>
          <View style={styles.rowText}>
            <Text style={styles.rowTitle}>{title}</Text>
            {subtitle ? <Text style={styles.small}>{subtitle}</Text> : null}
          </View>
          <ChevronRight size={18} color={muted} />
        </View>
      )}
    </Pressable>;
  return <SafeAreaView style={styles.screen} edges={['top', 'left', 'right']}>
    <AppHeader
      title={page === 'home' ? 'Student Profile' : page === 'edit' ? 'Edit Profile' : page === 'settings' ? 'App Settings' : page === 'help' ? 'Help & Support' : 'About PhyXara'}
      onBack={() => page === 'home' ? router.replace('/(tabs)') : open('home')}
      rightIcon="bell"
      backgroundColor="#F8FAFC"
    />
    <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
    <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
      {page === 'home' && <>
        <LinearGradient colors={['#F0E9FF', '#F8F5FF', '#FFFFFF']} style={styles.hero}>
          <View style={styles.heroAvatarRing}>
            {user?.hasImage
              ? <Image source={{ uri: user.imageUrl }} style={styles.heroAvatar} />
              : <LinearGradient colors={['#6169dc', '#2e51ff']} style={styles.heroAvatar}><Text style={styles.heroInitials}>{initials}</Text></LinearGradient>}
          </View>
          <Text style={styles.heroName} numberOfLines={2}>{fullName}</Text>
          <Text style={styles.heroEmail} numberOfLines={1}>{email}</Text>
          <View style={styles.classPill}><Text style={styles.pillText}>{preferences ? preferences.classLevel + ' · ' : ''}Sindh Textbook Board</Text></View>
          <Pressable accessibilityRole="button" accessibilityLabel="Edit profile" onPress={() => open('edit')} style={styles.editButton}>
            {({ pressed }) => <View style={[styles.editButtonContent, pressed && styles.rowPressed]}>
              <Pencil size={14} color={purple} /><Text style={styles.editText}>Edit Profile</Text>
            </View>}
          </Pressable>
        </LinearGradient>
        <View style={styles.stats}>{[[Zap, practicalOverview.statistics.xp, 'Total XP'], [Flame, practicalOverview.statistics.streak, 'Day Streak'], [Award, practicalOverview.percentage, 'Progress']].map(([Icon, value, label], i) => { const Symbol = Icon as typeof Zap; return <View key={String(label)} style={[styles.stat, i < 2 && styles.statDivider]}><Symbol size={17} color={purple} /><Text style={styles.statValue}>{practicalOverview.loaded ? String(value) + (i === 2 ? '%' : '') : '—'}</Text><Text style={styles.small}>{label as string}</Text></View>; })}</View>
        <Text style={styles.section}>Account</Text><View style={styles.group}>{row('Edit Profile', 'Name, photo and class', UserRound, () => open('edit'))}{row('App Settings', 'Reminders and streak time zone', Settings2, () => open('settings'))}</View>
        <Text style={styles.section}>Explore PhyXara</Text><View style={styles.group}>{row('Help & Support', 'Guides and FAQs', CircleHelp, () => open('help'))}{row('About PhyXara', 'Version and app information', Info, () => open('about'))}</View>
        <Pressable accessibilityRole="button" onPress={() => setLogout(true)} style={styles.logout}><LogOut size={17} color="#B4364B" /><Text style={styles.logoutText}>Log Out</Text></Pressable>
      </>}
      {page === 'edit' && <><View style={styles.photoArea}><Pressable accessibilityRole="button" accessibilityLabel="Choose profile photo" onPress={() => void pickPhoto()} style={styles.avatar}>{photo ? <Image source={{ uri: photo.uri }} style={styles.avatarImage} /> : user?.hasImage ? <Image source={{ uri: user.imageUrl }} style={styles.avatarImage} /> : <Text style={styles.initials}>{initials}</Text>}<View style={styles.camera}><Camera size={15} color="#FFFFFF" /></View></Pressable><Text style={styles.small}>Tap to change photo</Text></View><Text style={styles.fieldLabel}>Full name</Text><TextInput accessibilityLabel="Full name" value={name} onChangeText={setName} maxLength={80} style={styles.input} placeholder="Your name" placeholderTextColor={muted} /><Text style={styles.fieldLabel}>Email address</Text><Text style={styles.readOnly}>{email}</Text><Text style={styles.fieldLabel}>Class</Text><View style={styles.classChoices}>{classes.map(level => <Pressable key={level} accessibilityRole="button" accessibilityState={{ selected: selectedClass === level }} onPress={() => setSelectedClass(level)} style={[styles.classChoice, selectedClass === level && styles.classSelected]}><Text style={[styles.choiceText, selectedClass === level && { color: purple }]}>{level}</Text></Pressable>)}</View><Text style={styles.fieldLabel}>Education board</Text><Text style={styles.readOnly}>Sindh Textbook Board</Text><Text style={styles.small}>PhyXara currently supports the Sindh Textbook Board.</Text><Pressable accessibilityRole="button" disabled={busy} onPress={() => void saveProfile()} style={[styles.primary, busy && { opacity: 0.5 }]}>{busy ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.primaryText}>Save Changes</Text>}</Pressable></>}
      {page === 'settings' && <><Text style={styles.intro}>Your learning preferences</Text>{!preferences ? <View style={styles.feedback}>{failed ? <><Text style={styles.error}>Settings could not load. Check your connection and learning server.</Text><Pressable onPress={retry}><Text style={styles.link}>Retry settings</Text></Pressable></> : <ActivityIndicator color={purple} />}</View> : <>{failed && <Pressable onPress={retry} style={styles.feedback}><Text style={styles.error}>Showing saved settings. Tap to retry sync.</Text></Pressable>}<View style={styles.group}>{row('Learning reminders', preferences.reminders ? 'On' : 'Off', Bell, () => void savePreferences({ reminders: !preferences.reminders }))}</View><Text style={styles.small}>This preference is saved to your account. Device notifications are not enabled in this version.</Text><Text style={styles.section}>Streak time zone</Text><View style={styles.group}>{row(preferences.timeZone, 'Current streak time zone', Flame, () => void savePreferences({ timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone }))}</View><Text style={styles.small}>Tap to use your device time zone.</Text></>}{busy && <ActivityIndicator color={purple} />}</>}
      {page === 'help' && <><Text style={styles.intro}>Quick guides</Text><View style={styles.group}>{row('How do I scan a diagram?', 'Open AR Scanner, point at a textbook diagram, then explore the matched model.', ScanLine, () => router.push('/scanner'))}{row('How do I explore 3D models?', 'Open Explore, choose a chapter, and tap a model.', BookOpen, () => router.push('/library'))}{row('How do I track learning?', 'Complete chapters and quizzes. Your progress and badges update from saved activity.', Award, () => router.push('/progress'))}</View><Text style={styles.section}>FAQs</Text><Text style={styles.answer}>Can I learn offline? Completed chapters and practical activity are saved locally and synced when your learning server is available.</Text><Text style={styles.answer}>Which board is supported? Sindh Textbook Board, Classes 9–12.</Text></>}
      {page === 'about' && <View style={styles.about}><PhyXaraLogo size={64} /><Text style={styles.name}>Phy<Text style={{ color: purple }}>Xara</Text></Text><Text style={styles.email}>AI-Powered AR Learning</Text><Text style={styles.answer}>Explore Sindh Board physics through interactive chapters, 3D models, AR scanning and practical activities.</Text><Text style={styles.small}>Version {Constants.expoConfig?.version || 'Unknown'}</Text><Text style={styles.small}>© {new Date().getFullYear()} PhyXara</Text></View>}
      {!!message && <Text accessibilityRole="alert" style={styles.success}>{message}</Text>}{!!error && <Text accessibilityRole="alert" style={styles.error}>{error}</Text>}
    </ScrollView></KeyboardAvoidingView>
    <BottomTabBar activeTab="profile" />
    <Modal visible={logout} transparent animationType="fade" onRequestClose={() => setLogout(false)}><View style={styles.scrim}><View style={styles.dialog}><Text style={styles.name}>Log out?</Text><Text style={styles.email}>Your current session will end on this device.</Text>{!!error && <Text style={styles.error}>{error}</Text>}<View style={styles.dialogActions}><Pressable onPress={() => setLogout(false)} style={styles.secondary}><Text style={styles.choiceText}>Cancel</Text></Pressable><Pressable onPress={() => void doLogout()} disabled={busy} style={styles.danger}>{busy ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.primaryText}>Log Out</Text>}</Pressable></View></View></View></Modal>
  </SafeAreaView>;
}

const styles = StyleSheet.create({
  rowContent: { flex: 1, minWidth: 0, flexDirection: 'row', alignItems: 'center', gap: 12 },
  rowText: { flex: 1, minWidth: 0 },
  rowPressed: { opacity: 0.6 },
  editButtonContent: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 7 },
  screen: { flex: 1, backgroundColor: '#FBFAFF' }, content: { width: '100%', maxWidth: 540, alignSelf: 'center', paddingHorizontal: 20, paddingTop: 16, paddingBottom: 32, gap: 12 },
  hero: { alignItems: 'center', paddingHorizontal: 20, paddingTop: 20, paddingBottom: 22, borderRadius: 26, gap: 6, overflow: 'hidden' },
  heroAvatarRing: { width: 84, height: 84, borderRadius: 42, padding: 4, backgroundColor: '#FFFFFF', alignItems: 'center', justifyContent: 'center', marginBottom: 5, shadowColor: '#702EFF', shadowOpacity: 0.14, shadowRadius: 12, shadowOffset: { width: 0, height: 5 }, elevation: 3 },
  heroAvatar: { width: 76, height: 76, borderRadius: 38, alignItems: 'center', justifyContent: 'center' },
  heroInitials: { color: '#FFFFFF', fontFamily: 'AuthPoppins-SemiBold', fontSize: 26, lineHeight: 34 },
  heroName: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 20, lineHeight: 27, color: navy, textAlign: 'center' },
  heroEmail: { fontFamily: 'AuthInter-Regular', fontSize: 12, lineHeight: 18, color: '#727A96', textAlign: 'center', maxWidth: '100%' },
  avatar: { width: 80, height: 80, borderRadius: 40, backgroundColor: purple, justifyContent: 'center', alignItems: 'center' }, avatarImage: { width: 80, height: 80, borderRadius: 40 }, initials: { color: '#FFFFFF', fontFamily: 'AuthPoppins-Bold', fontSize: 26 }, camera: { position: 'absolute', bottom: 0, right: 0, backgroundColor: purple, padding: 6, borderRadius: 20 }, name: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 19, color: navy, textAlign: 'center' }, email: { fontFamily: 'AuthInter-Regular', fontSize: 12, color: muted, textAlign: 'center' },
  classPill: { backgroundColor: '#FFFFFF', borderRadius: 16, paddingHorizontal: 12, paddingVertical: 6, marginTop: 2 }, pillText: { fontFamily: 'AuthInter-Medium', fontSize: 11, color: purple, textAlign: 'center' },
  editButton: { marginTop: 7, minHeight: 40, paddingHorizontal: 17, borderRadius: 20, borderColor: '#DED2FF', borderWidth: 1, backgroundColor: '#FFFFFF', flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 7 }, editText: { color: purple, fontFamily: 'AuthInter-Medium', fontSize: 12 },
  stats: { flexDirection: 'row', paddingVertical: 16, borderRadius: 24, backgroundColor: '#FFFFFF' }, stat: { flex: 1, minWidth: 0, alignItems: 'center', gap: 3 }, statDivider: { borderRightWidth: 1, borderRightColor: lavender }, statValue: { fontFamily: 'AuthPoppins-Bold', fontSize: 18, color: navy }, small: { fontFamily: 'AuthInter-Regular', fontSize: 11, lineHeight: 17, color: muted }, section: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 13, color: navy, marginTop: 8 }, group: { borderRadius: 20, backgroundColor: '#FFFFFF', paddingHorizontal: 12 }, row: { minHeight: 64, flexDirection: 'row', alignItems: 'center', gap: 12, paddingVertical: 8 }, rowIcon: { width: 36, height: 36, backgroundColor: lavender, borderRadius: 12, alignItems: 'center', justifyContent: 'center' }, rowTitle: { fontFamily: 'AuthInter-Medium', fontSize: 13, color: navy }, logout: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', minHeight: 48, gap: 8 }, logoutText: { fontFamily: 'AuthInter-Medium', fontSize: 13, color: '#B4364B' },
  photoArea: { alignItems: 'center', gap: 8, paddingVertical: 20 }, fieldLabel: { fontFamily: 'AuthInter-Medium', fontSize: 12, color: navy, marginTop: 6 }, input: { backgroundColor: '#FFFFFF', borderRadius: 14, minHeight: 48, paddingHorizontal: 14, color: navy, fontFamily: 'AuthInter-Regular' }, readOnly: { minHeight: 48, backgroundColor: lavender, borderRadius: 14, paddingHorizontal: 14, textAlignVertical: 'center', color: navy, fontFamily: 'AuthInter-Regular', fontSize: 13 }, classChoices: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 }, classChoice: { minHeight: 42, paddingHorizontal: 12, borderRadius: 14, backgroundColor: '#FFFFFF', justifyContent: 'center' }, classSelected: { backgroundColor: lavender, borderWidth: 1, borderColor: purple }, choiceText: { fontFamily: 'AuthInter-Medium', fontSize: 12, color: navy }, primary: { backgroundColor: purple, minHeight: 48, borderRadius: 14, alignItems: 'center', justifyContent: 'center', marginTop: 14 }, primaryText: { color: '#FFFFFF', fontFamily: 'AuthInter-Medium', fontSize: 13 }, intro: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 16, color: navy }, feedback: { padding: 16, backgroundColor: lavender, borderRadius: 16, gap: 10 }, link: { color: purple, fontFamily: 'AuthInter-Medium' }, error: { color: '#B4364B', fontFamily: 'AuthInter-Medium', fontSize: 12, padding: 8 }, success: { color: '#127A5A', fontFamily: 'AuthInter-Medium', fontSize: 12, padding: 8 }, answer: { color: navy, fontFamily: 'AuthInter-Regular', fontSize: 13, lineHeight: 20, backgroundColor: '#FFFFFF', borderRadius: 16, padding: 14 }, about: { alignItems: 'center', gap: 12, paddingVertical: 40 }, scrim: { flex: 1, backgroundColor: '#0A103A80', justifyContent: 'center', padding: 24 }, dialog: { backgroundColor: '#FFFFFF', borderRadius: 24, padding: 22, gap: 14 }, dialogActions: { flexDirection: 'row', justifyContent: 'flex-end', gap: 12 }, secondary: { padding: 12 }, danger: { backgroundColor: '#B4364B', paddingHorizontal: 18, paddingVertical: 12, borderRadius: 12 },
});

export default ProfileScreen;
