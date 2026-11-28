import { router } from 'expo-router';
import { Bell } from 'lucide-react-native';
import React from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import { useLearningData } from '../services/learningService';

export interface LearningNotification {
  id: string;
  title: string;
  body: string;
  occurredAt: string;
  destination: 'practical' | 'chapter' | 'progress';
  number?: number;
  chapterId?: string;
  read: boolean;
}
export interface NotificationInbox {
  notifications: LearningNotification[];
  unreadCount: number;
}

export function NotificationBell() {
  const { data } = useLearningData<NotificationInbox>('/notifications');
  const count = data?.unreadCount ?? 0;
  return <Pressable accessibilityRole="button" accessibilityLabel={count ? `Notifications, ${count} unread` : 'Notifications'}
    onPress={() => router.push('/notifications')} style={({ pressed }) => [styles.button, pressed && { opacity: 0.7 }]}>
    <Bell size={18} color="#101A43" />
    {count > 0 && <View style={styles.badge}><Text style={styles.badgeText}>{count > 9 ? '9+' : count}</Text></View>}
  </Pressable>;
}

const styles = StyleSheet.create({
  button: { width: 40, height: 40, borderRadius: 20, backgroundColor: '#FFFFFF', borderWidth: 1,
    borderColor: '#E2E8F0', alignItems: 'center', justifyContent: 'center' },
  badge: { position: 'absolute', right: -3, top: -3, minWidth: 17, height: 17, borderRadius: 9,
    backgroundColor: '#702EFF', alignItems: 'center', justifyContent: 'center', paddingHorizontal: 2 },
  badgeText: { fontFamily: 'AuthInter-Medium', fontSize: 9, color: '#FFFFFF' },
});
