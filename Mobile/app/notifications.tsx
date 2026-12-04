import { router } from 'expo-router';
import { ArrowLeft, Bell, ChevronRight, Trash2 } from 'lucide-react-native';
import React, { useState } from 'react';
import { ActivityIndicator, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { BottomTabBar } from '../src/components/BottomTabBar';
import { type LearningNotification, type NotificationInbox } from '../src/components/NotificationBell';
import { useLearningAccount, useLearningData } from '../src/services/learningService';

export default function NotificationsScreen() {
  const { data, failed, retry } = useLearningData<NotificationInbox>('/notifications');
  const { request } = useLearningAccount();
  const [opening, setOpening] = useState<string>();
  const [removing, setRemoving] = useState<string>();
  const [removed, setRemoved] = useState<string[]>([]);
  const [removeError, setRemoveError] = useState(false);
  const visible = data?.notifications.filter(item => !removed.includes(item.id));
  const unread = visible?.filter(item => !item.read).length ?? 0;
  const open = async (item: LearningNotification) => {
    if (opening || removing) return;
    setOpening(item.id);
    try { if (!item.read) await request(`/notifications/${item.id}/read`, { method: 'POST' }); }
    catch { /* Still open the saved activity when read-state sync fails. */ }
    finally { setOpening(undefined); retry(); }
    if (item.destination === 'practical' && item.number) {
      if (item.number >= 101) router.push({ pathname: '/practical-10', params: { experiment: String(item.number - 100) } });
      else router.push({ pathname: '/practical', params: { experiment: String(item.number) } });
    }
    else if (item.destination === 'chapter' && item.chapterId) router.push({ pathname: '/electricity', params: { chapterId: item.chapterId } });
    else router.push('/progress');
  };
  const remove = async (item: LearningNotification) => {
    if (opening || removing) return;
    setRemoving(item.id);
    setRemoveError(false);
    try {
      await request(`/notifications/${item.id}`, { method: 'DELETE' });
      setRemoved(ids => [...ids, item.id]);
      retry();
    } catch {
      setRemoveError(true);
    } finally {
      setRemoving(undefined);
    }
  };
  return <SafeAreaView style={styles.screen} edges={['top', 'left', 'right']}>
    <View style={styles.header}><Pressable accessibilityRole="button" accessibilityLabel="Go back" onPress={() => router.back()} style={styles.back}><ArrowLeft size={20} color="#172044" /></Pressable><Text accessibilityRole="header" style={styles.title}>Notifications</Text><View style={styles.back} /></View>
    <ScrollView contentContainerStyle={styles.content} showsVerticalScrollIndicator={false}>
      {data && <Text style={styles.summary}>{unread ? `${unread} unread` : 'All caught up'}</Text>}
      {!data && !failed && <View style={styles.center}><ActivityIndicator color="#702EFF" /><Text style={styles.body}>Loading notifications…</Text></View>}
      {failed && <Pressable onPress={retry} style={styles.error}><Text style={styles.body}>{data ? 'Showing saved notifications. Tap to retry sync.' : 'Notifications could not load. Tap to retry.'}</Text></Pressable>}
      {removeError && <Text style={styles.removeError}>Notification could not be removed. Please try again.</Text>}
      {visible?.length === 0 && <View style={styles.center}><Bell size={28} color="#702EFF" /><Text style={styles.emptyTitle}>No notifications yet</Text><Text style={styles.body}>Complete a chapter, practical, quiz, or explore a 3D model to see updates here.</Text></View>}
      {visible?.map(item => <View key={item.id} style={[styles.item, !item.read && styles.unread]}>
        <Pressable accessibilityRole="button" accessibilityLabel={`${item.title}. ${item.body}. ${item.read ? 'Read' : 'Unread'}. Open.`} disabled={Boolean(opening || removing)} onPress={() => void open(item)} style={({ pressed }) => [styles.open, pressed && { opacity: 0.7 }]}>
          <View style={[styles.dot, item.read && styles.readDot]} />
          <View style={{ flex: 1 }}><Text style={styles.itemTitle}>{item.title}</Text><Text style={styles.body}>{item.body}</Text><Text style={styles.time}>{new Date(item.occurredAt).toLocaleString()}</Text></View>
          <ChevronRight size={17} color="#858BA0" />
        </Pressable>
        <Pressable accessibilityRole="button" accessibilityLabel={`Remove ${item.title} notification`} disabled={Boolean(opening || removing)} onPress={() => void remove(item)} style={styles.remove}>
          {removing === item.id ? <ActivityIndicator size="small" color="#69718A" /> : <Trash2 size={18} color="#69718A" />}
        </Pressable>
      </View>)}
    </ScrollView>
    <BottomTabBar />
  </SafeAreaView>;
}
const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: '#F8F6FF' }, header: { height: 60, paddingHorizontal: 20, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }, back: { width: 36, height: 36, justifyContent: 'center' }, title: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 18, color: '#172044' }, content: { paddingHorizontal: 20, paddingBottom: 30, gap: 10 }, summary: { fontFamily: 'AuthInter-Medium', fontSize: 12, color: '#702EFF', marginBottom: 4 }, center: { backgroundColor: '#FFFFFF', borderRadius: 22, padding: 28, alignItems: 'center', gap: 12, marginTop: 20 }, emptyTitle: { fontFamily: 'AuthPoppins-SemiBold', fontSize: 16, color: '#172044' }, body: { fontFamily: 'AuthInter-Regular', fontSize: 12, lineHeight: 18, color: '#69718A' }, error: { backgroundColor: '#FFF0EC', borderRadius: 16, padding: 14 }, removeError: { color: '#B42338', fontFamily: 'AuthInter-Regular', fontSize: 12 }, item: { backgroundColor: '#FFFFFF', borderRadius: 18, padding: 14, minHeight: 82, flexDirection: 'row', alignItems: 'center', gap: 8 }, open: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: 12 }, remove: { width: 32, height: 40, alignItems: 'center', justifyContent: 'center' }, unread: { backgroundColor: '#F0E9FF' }, dot: { width: 9, height: 9, borderRadius: 5, backgroundColor: '#702EFF' }, readDot: { backgroundColor: '#D6D0E7' }, itemTitle: { fontFamily: 'AuthInter-Medium', fontSize: 13, color: '#172044' }, time: { fontFamily: 'AuthInter-Regular', fontSize: 10, color: '#858BA0', marginTop: 5 },
});
