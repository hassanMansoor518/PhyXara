import AsyncStorage from '@react-native-async-storage/async-storage';
import { useAuth } from '@clerk/expo';
import { router, useLocalSearchParams } from 'expo-router';
import { AlertCircle, RefreshCw, Send, Sparkles } from 'lucide-react-native';
import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Keyboard,
  KeyboardAvoidingView,
  Platform,
  Pressable,
  ScrollView,
  Text,
  TextInput,
  View,
} from 'react-native';
import { SafeAreaView, useSafeAreaInsets } from 'react-native-safe-area-context';
import { AppHeader } from '../components/AppHeader';
import { ChatBubble } from '../components/ChatBubble';
import { aiService } from '../services/aiService';
import { INTERNET_REQUIRED_MESSAGE, isInternetAvailable, showInternetRequired } from '../services/connectivity';
import { newEventId } from '../services/learningService';
import { ChatMessage } from '../types';

const createWelcomeMessage = (): ChatMessage => ({
  id: '1',
  sender: 'tutor',
  text: 'Hello! I am your AI Physics Tutor. Ask me any question about physics concepts, Sindh Board diagrams, formulas, or step-by-step numerical solutions.',
  timestamp: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
});

const chatStorageKey = (userId: string) => `@phyxara_ai_chat:${userId}`;

export const AITutorScreen: React.FC = () => {
  const { isLoaded, userId } = useAuth();
  const insets = useSafeAreaInsets();
  const params = useLocalSearchParams<{ initialQuestion?: string; topicName?: string }>();
  const topicName = typeof params?.topicName === 'string' ? params.topicName : undefined;
  const initialQuestion = typeof params?.initialQuestion === 'string' ? params.initialQuestion : undefined;

  const [inputText, setInputText] = useState('');
  const [messages, setMessages] = useState<ChatMessage[]>(() => [createWelcomeMessage()]);
  const [loadedHistoryOwner, setLoadedHistoryOwner] = useState<string | null>(null);
  const [isTyping, setIsTyping] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [keyboardOverlap, setKeyboardOverlap] = useState(0);
  const [isKeyboardOpen, setIsKeyboardOpen] = useState(false);

  const containerRef = useRef<View>(null);
  const scrollViewRef = useRef<ScrollView>(null);
  const mounted = useRef(true);
  const requestPending = useRef(false);
  const lastQuestionRef = useRef<string | null>(null);
  const initialSentRef = useRef(false);
  const saveQueueRef = useRef<Promise<void>>(Promise.resolve());
  const historyReady = isLoaded && (!userId || loadedHistoryOwner === userId);

  useEffect(() => {
    let active = true;
    setLoadedHistoryOwner(null);
    setMessages([createWelcomeMessage()]);
    if (!isLoaded || !userId) return () => { active = false; };

    void AsyncStorage.getItem(chatStorageKey(userId)).then((raw) => {
      if (!active) return;
      let saved: ChatMessage[] = [];
      try {
        const parsed: unknown = raw ? JSON.parse(raw) : [];
        if (Array.isArray(parsed)) {
          saved = parsed.filter((item): item is ChatMessage =>
            item !== null && typeof item === 'object' &&
            typeof item.id === 'string' && typeof item.text === 'string' &&
            typeof item.timestamp === 'string' &&
            (item.sender === 'user' || item.sender === 'tutor')
          );
        }
      } catch { /* Ignore a damaged local chat record. */ }
      setMessages(saved.length ? saved : [createWelcomeMessage()]);
      setLoadedHistoryOwner(userId);
    }).catch(() => {
      if (active) setLoadedHistoryOwner(userId);
    });
    return () => { active = false; };
  }, [isLoaded, userId]);

  useEffect(() => {
    if (!userId || loadedHistoryOwner !== userId) return;
    const key = chatStorageKey(userId);
    const value = JSON.stringify(messages);
    saveQueueRef.current = saveQueueRef.current
      .catch(() => {})
      .then(() => AsyncStorage.setItem(key, value))
      .catch(() => {});
  }, [messages, userId, loadedHistoryOwner]);

  useEffect(() => {
    mounted.current = true;
    void isInternetAvailable().then((online) => {
      if (!online && mounted.current) {
        setErrorMessage(INTERNET_REQUIRED_MESSAGE);
      }
    });
    return () => {
      mounted.current = false;
    };
  }, []);

  useEffect(() => {
    const showEvent = Platform.OS === 'ios' ? 'keyboardWillShow' : 'keyboardDidShow';
    const hideEvent = Platform.OS === 'ios' ? 'keyboardWillHide' : 'keyboardDidHide';

    const showSub = Keyboard.addListener(showEvent, (event) => {
      setIsKeyboardOpen(true);
      if (Platform.OS === 'android') {
        const keyboardScreenY = event?.endCoordinates?.screenY;
        if (typeof keyboardScreenY === 'number' && containerRef.current?.measureInWindow) {
          containerRef.current.measureInWindow((_x, y, _w, height) => {
            if (!mounted.current) return;
            const overlap = Math.max(0, y + height - keyboardScreenY);
            setKeyboardOverlap(overlap);
          });
        }
      }
      setTimeout(() => {
        scrollViewRef.current?.scrollToEnd({ animated: true });
      }, 80);
    });

    const hideSub = Keyboard.addListener(hideEvent, () => {
      setIsKeyboardOpen(false);
      setKeyboardOverlap(0);
    });

    return () => {
      showSub.remove();
      hideSub.remove();
    };
  }, []);

  const suggestedPrompts = [
    'Explain simply',
    'Give an example',
    'Show formula',
    'Explain step by step',
    'How does an electric motor work?',
    "What is Fleming's Left-Hand Rule?",
  ];

  useEffect(() => {
    scrollViewRef.current?.scrollToEnd({ animated: true });
  }, [messages, isTyping, errorMessage]);

  const handleSend = async (
    textToSend?: string,
    options?: { skipAppendUser?: boolean }
  ) => {
    const text = (textToSend ?? inputText).trim();
    if (!text || requestPending.current || !historyReady) return;

    requestPending.current = true;
    setErrorMessage(null);
    lastQuestionRef.current = text;

    let historyForRequest = messages;
    if (!options?.skipAppendUser) {
      const userMsg: ChatMessage = {
        id: newEventId(),
        sender: 'user',
        text,
        timestamp: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
      };
      historyForRequest = [...messages, userMsg];
      setMessages(historyForRequest);
      setInputText('');
    }

    if (!(await isInternetAvailable())) {
      requestPending.current = false;
      if (mounted.current) {
        setErrorMessage(INTERNET_REQUIRED_MESSAGE);
      }
      showInternetRequired(() => {
        void handleSend(text, { skipAppendUser: true });
      });
      return;
    }

    setIsTyping(true);

    try {
      const response = await aiService.askTutor(text, {
        history: historyForRequest.slice(-11, -1),
        topicName,
      });
      if (mounted.current) {
        lastQuestionRef.current = null;
        setMessages((prev) => [...prev, response]);
      }
    } catch (err) {
      if (mounted.current) {
        const message =
          err instanceof Error && err.message
            ? err.message
            : 'Failed to load response. Please check your connection.';
        setErrorMessage(message);
      }
    } finally {
      requestPending.current = false;
      if (mounted.current) {
        setIsTyping(false);
      }
    }
  };

  useEffect(() => {
    if (initialQuestion && historyReady && !initialSentRef.current) {
      initialSentRef.current = true;
      const lastUserMessage = [...messages].reverse().find((message) => message.sender === 'user');
      if (lastUserMessage?.text !== initialQuestion) void handleSend(initialQuestion);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialQuestion, historyReady]);

  const handleRetry = () => {
    const questionToRetry =
      lastQuestionRef.current ||
      [...messages].reverse().find((m) => m.sender === 'user')?.text;
    if (questionToRetry) {
      void handleSend(questionToRetry, { skipAppendUser: true });
    }
  };

  const canSend = historyReady && Boolean(inputText.trim()) && !isTyping;
  const bottomSafePadding = isKeyboardOpen
    ? Platform.OS === 'android'
      ? keyboardOverlap
      : 0
    : insets.bottom;

  return (
    <SafeAreaView className="flex-1 bg-[#F8FAFC]" edges={['top', 'left', 'right']}>
      {/* Header */}
      <AppHeader
        title="AI Physics Tutor"
        subtitle={topicName}
        rightIcon="none"
        onBack={() => (router.canGoBack() ? router.back() : router.replace('/(tabs)'))}
      />

      <View
        ref={containerRef}
        collapsable={false}
        className="flex-1"
        style={{ paddingBottom: bottomSafePadding }}
      >
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : undefined}
          className="flex-1"
        >
          {/* Messages List */}
          <ScrollView
            ref={scrollViewRef}
            style={{ flex: 1 }}
            contentContainerStyle={{ paddingTop: 12, paddingBottom: 16, flexGrow: 1 }}
            keyboardShouldPersistTaps="handled"
            keyboardDismissMode="on-drag"
            showsVerticalScrollIndicator={false}
          >
            {messages.map((msg) => (
              <ChatBubble key={msg.id} message={msg} />
            ))}

            {isTyping && (
              <View className="flex-row items-center px-5 py-2">
                <View className="w-8 h-8 rounded-full bg-[#EFF6FF] items-center justify-center mr-2 border border-[#DBEAFE]">
                  <ActivityIndicator size="small" color="#2563EB" />
                </View>
                <Sparkles size={14} color="#2563EB" />
                <Text className="text-xs text-[#64748B] italic ml-1.5">
                  Tutor is generating explanation...
                </Text>
              </View>
            )}

            {errorMessage && (
              <View className="mx-5 my-2 p-3.5 bg-red-50 rounded-2xl border border-red-200 flex-row items-center justify-between">
                <View className="flex-row items-center flex-1 mr-2">
                  <AlertCircle size={16} color="#DC2626" />
                  <Text className="text-xs text-[#DC2626] font-semibold ml-2 flex-1">
                    {errorMessage}
                  </Text>
                </View>
                <Pressable
                  accessibilityRole="button"
                  accessibilityLabel="Retry sending message"
                  onPress={handleRetry}
                  disabled={isTyping || !historyReady}
                  className="bg-white px-2.5 py-1.5 rounded-lg border border-red-200 flex-row items-center active:bg-red-50"
                >
                  <RefreshCw size={12} color="#DC2626" />
                  <Text className="text-[11px] font-bold text-[#DC2626] ml-1">Retry</Text>
                </Pressable>
              </View>
            )}
          </ScrollView>

          {/* Quick Suggestion Chips */}
          <View className="py-2.5 px-4 bg-white border-t border-[#E2E8F0]">
            <ScrollView
              horizontal
              keyboardShouldPersistTaps="handled"
              showsHorizontalScrollIndicator={false}
              className="flex-row"
            >
              {suggestedPrompts.map((prompt, index) => (
                <Pressable
                  key={index}
                  disabled={isTyping || !historyReady}
                  accessibilityRole="button"
                  accessibilityState={{ disabled: isTyping || !historyReady }}
                  onPress={() => void handleSend(prompt)}
                  className="bg-[#F0F7FF] border border-[#BFDBFE] rounded-full px-3.5 py-1.5 mr-2 active:bg-[#DBEAFE]"
                >
                  <Text className="text-xs font-bold text-[#2563EB]">{prompt}</Text>
                </Pressable>
              ))}
            </ScrollView>
          </View>

          {/* Bottom Chat Input */}
          <View className="px-4 py-3 bg-white border-t border-[#E2E8F0] flex-row items-end">
            <TextInput
              value={inputText}
              onChangeText={setInputText}
              placeholder="Ask a physics question..."
              placeholderTextColor="#64748B"
              multiline
              maxLength={1000}
              textAlignVertical="center"
              className="flex-1 bg-[#F8FAFC] rounded-2xl px-4 py-2.5 text-sm text-[#0F172A] mr-2.5 border border-[#E2E8F0] max-h-28"
              onSubmitEditing={() => void handleSend()}
              blurOnSubmit={false}
              returnKeyType="send"
            />

            <Pressable
              accessibilityRole="button"
              accessibilityLabel="Send message"
              onPress={() => void handleSend()}
              disabled={!canSend}
              className={`w-11 h-11 rounded-2xl items-center justify-center shadow-sm ${
                canSend ? 'bg-[#2563EB] active:bg-[#1D4ED8]' : 'bg-[#E2E8F0]'
              }`}
            >
              <Send size={18} color={canSend ? '#FFFFFF' : '#94A3B8'} />
            </Pressable>
          </View>
        </KeyboardAvoidingView>
      </View>
    </SafeAreaView>
  );
};

export default AITutorScreen;
