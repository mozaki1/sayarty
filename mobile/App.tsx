import React, { useEffect, useRef, useState } from 'react';
import {
  Alert,
  I18nManager,
  Platform,
  Pressable,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { StatusBar } from 'expo-status-bar';
import { Ionicons } from '@expo/vector-icons';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { getApiBaseUrl, sayartyApi } from './src/api/sayartyApi';
import { CarDetailScreen } from './src/screens/CarDetailScreen';
import { ResultsScreen } from './src/screens/ResultsScreen';
import { SellByVoiceScreen } from './src/screens/SellByVoiceScreen';
import { VoiceHomeScreen } from './src/screens/VoiceHomeScreen';
import { colors } from './src/theme/colors';
import { AppLang, ConversationTurn, RankedCarDto, VoiceSearchResponse } from './src/types/sayarty';
import { SpeakOutcome, speakIraqiReply, stopIraqiSpeech, unlockWebAudio } from './src/utils/iraqiSpeaker';

// Enable Arabic RTL support natively for Iraqi users
I18nManager.allowRTL(true);

type TabKey = 'voice' | 'results' | 'sell';

export interface VoiceInputPayload {
  transcriptText?: string;
  audioBase64?: string;
  audioMimeType?: string;
  previewText?: string;
}

export default function App() {
  const [lang, setLang] = useState<AppLang>('ar');
  const [activeTab, setActiveTab] = useState<TabKey>('voice');
  const [selectedCar, setSelectedCar] = useState<RankedCarDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [allCars, setAllCars] = useState<RankedCarDto[]>([]);
  const [searchResult, setSearchResult] = useState<VoiceSearchResponse | null>(null);
  const [conversation, setConversation] = useState<ConversationTurn[]>([]);
  const [pendingSpeechPreview, setPendingSpeechPreview] = useState<string | null>(null);
  const [serverOnline, setServerOnline] = useState<boolean | null>(null);
  const [serverVoiceAiReady, setServerVoiceAiReady] = useState(false);
  const [voiceReplyEnabled, setVoiceReplyEnabled] = useState(true);
  const [handsFreeEnabled, setHandsFreeEnabled] = useState(true);
  const [autoListenNonce, setAutoListenNonce] = useState(0);
  const [voiceEngineBadge, setVoiceEngineBadge] = useState<SpeakOutcome | null>(null);
  const [errorBanner, setErrorBanner] = useState<string | null>(null);

  const handsFreeRef = useRef(handsFreeEnabled);
  const voiceReplyRef = useRef(voiceReplyEnabled);
  const activeTabRef = useRef(activeTab);
  const selectedCarRef = useRef(selectedCar);
  const autoListenTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const ttsGenerationRef = useRef(0);

  handsFreeRef.current = handsFreeEnabled;
  voiceReplyRef.current = voiceReplyEnabled;
  activeTabRef.current = activeTab;
  selectedCarRef.current = selectedCar;

  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);

  useEffect(() => {
    void loadInitialListings();
    return () => {
      if (autoListenTimerRef.current) clearTimeout(autoListenTimerRef.current);
    };
  }, []);

  function cancelPendingAutoListen() {
    if (autoListenTimerRef.current) {
      clearTimeout(autoListenTimerRef.current);
      autoListenTimerRef.current = null;
    }
  }

  function scheduleHandsFreeFollowUp() {
    cancelPendingAutoListen();
    if (!handsFreeRef.current || !voiceReplyRef.current) return;
    // Brief 250ms echo-decay pause after Sayarty finishes speaking so conversation feels snappy & fluid
    autoListenTimerRef.current = setTimeout(() => {
      if (handsFreeRef.current && activeTabRef.current === 'results' && !selectedCarRef.current) {
        setAutoListenNonce((n) => n + 1);
      }
    }, 250);
  }

  async function loadInitialListings() {
    try {
      const [health, cars] = await Promise.all([
        sayartyApi.checkHealth(),
        sayartyApi.getAllListings(),
      ]);
      setServerVoiceAiReady(health.voiceAudioAiConfigured);
      setAllCars(cars);
      setServerOnline(true);
    } catch {
      setServerOnline(false);
    }
  }

  function appendConversationTurns(res: VoiceSearchResponse, fallbackUserText?: string): string {
    const stamp = `${Date.now()}-${Math.random().toString(36).slice(2, 6)}`;
    const heard = (res.transcriptAr || fallbackUserText || '').trim();
    const assistantId = `a-${stamp}`;
    const additions: ConversationTurn[] = [];
    if (heard) {
      additions.push({
        id: `u-${stamp}`,
        role: 'user',
        textAr: heard,
      });
    }
    additions.push({
      id: assistantId,
      role: 'assistant',
      textAr: res.spokenReplyAr,
      textEn: res.spokenReplyEn,
      audioBase64: res.spokenAudioBase64,
      audioMimeType: res.spokenAudioMimeType,
      audioEngine: res.spokenAudioEngine,
      matchCount: res.cars.length,
    });
    setConversation((prev) => [...prev, ...additions]);
    return assistantId;
  }

  async function playDeferredIraqiVoice(assistantTurnId: string, res: VoiceSearchResponse) {
    if (!voiceReplyRef.current || !res.spokenReplyAr?.trim()) return;
    const myGen = ++ttsGenerationRef.current;
    const onDone = res.shouldAutoListen === false ? undefined : scheduleHandsFreeFollowUp;

    let audioBase64 = res.spokenAudioBase64 ?? null;
    let audioMimeType = res.spokenAudioMimeType ?? null;
    let audioEngine = res.spokenAudioEngine ?? null;

    if (!audioBase64) {
      try {
        const spoken = await sayartyApi.speakIraqi(res.spokenReplyAr);
        if (myGen !== ttsGenerationRef.current || !voiceReplyRef.current) return;
        audioBase64 = spoken.audioBase64 ?? null;
        audioMimeType = spoken.mimeType ?? null;
        audioEngine = spoken.engine ?? null;
        if (audioBase64) {
          setConversation((prev) =>
            prev.map((turn) =>
              turn.id === assistantTurnId
                ? { ...turn, audioBase64, audioMimeType, audioEngine }
                : turn
            )
          );
        }
      } catch {
        // fall back cleanly to device speech if TTS fails
      }
    }

    if (myGen !== ttsGenerationRef.current || !voiceReplyRef.current) return;
    const outcome = await speakIraqiReply(res.spokenReplyAr, audioBase64, audioMimeType, onDone);
    setVoiceEngineBadge(outcome);
  }

  async function handleVoiceSearch(args: VoiceInputPayload) {
    ttsGenerationRef.current += 1;
    cancelPendingAutoListen();
    unlockWebAudio();
    setErrorBanner(null);
    setPendingSpeechPreview(args.previewText ?? args.transcriptText ?? null);
    setLoading(true);
    try {
      const res = await sayartyApi.voiceSearch({
        transcriptText: args.transcriptText ?? null,
        audioBase64: args.audioBase64 ?? null,
        audioMimeType: args.audioMimeType ?? null,
        sessionId: searchResult?.sessionId ?? null,
        lang,
        deferTts: true,
      });
      setSearchResult(res);
      const assistantTurnId = appendConversationTurns(res, args.previewText ?? args.transcriptText);
      setServerOnline(true);
      setSelectedCar(null);
      setActiveTab('results');
      setPendingSpeechPreview(null);
      setLoading(false);
      // Stream Baghdadi voice immediately in background so transcript + cars appear ~3.5s faster!
      void playDeferredIraqiVoice(assistantTurnId, res);
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      const fullMsg = `${t('تعذر معالجة الصوت:', 'Voice search error:')} ${msg}`;
      setErrorBanner(fullMsg);
      if (Platform.OS !== 'web') {
        Alert.alert(
          t('تعذر الاتصال بخادم سيارتي', 'Cannot Reach Sayarty Server'),
          `${msg}\n\nAPI: ${getApiBaseUrl()}`
        );
      }
      setPendingSpeechPreview(null);
      setLoading(false);
    }
  }

  async function handleRefine(args: VoiceInputPayload) {
    ttsGenerationRef.current += 1;
    cancelPendingAutoListen();
    unlockWebAudio();
    setErrorBanner(null);
    setPendingSpeechPreview(args.previewText ?? args.transcriptText ?? null);
    setLoading(true);
    try {
      const res = await sayartyApi.voiceRefine({
        transcriptText: args.transcriptText ?? null,
        audioBase64: args.audioBase64 ?? null,
        audioMimeType: args.audioMimeType ?? null,
        sessionId: searchResult?.sessionId ?? null,
        lang,
        deferTts: true,
      });
      setSearchResult(res);
      const assistantTurnId = appendConversationTurns(res, args.previewText ?? args.transcriptText);
      setServerOnline(true);
      setPendingSpeechPreview(null);
      setLoading(false);
      void playDeferredIraqiVoice(assistantTurnId, res);
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      setErrorBanner(msg);
      if (Platform.OS !== 'web') {
        Alert.alert(t('خطأ', 'Error'), msg);
      }
      setPendingSpeechPreview(null);
      setLoading(false);
    }
  }

  async function handleReplayTurn(turn: ConversationTurn) {
    ttsGenerationRef.current += 1;
    cancelPendingAutoListen();
    unlockWebAudio();
    let audioBase64 = turn.audioBase64 ?? null;
    let audioMimeType = turn.audioMimeType ?? null;
    if (!audioBase64) {
      try {
        const spoken = await sayartyApi.speakIraqi(turn.textAr);
        audioBase64 = spoken.audioBase64 ?? null;
        audioMimeType = spoken.mimeType ?? null;
        if (audioBase64) {
          setConversation((prev) =>
            prev.map((item) =>
              item.id === turn.id
                ? { ...item, audioBase64, audioMimeType, audioEngine: spoken.engine ?? null }
                : item
            )
          );
        }
      } catch {
        // ignore and fall back
      }
    }
    const outcome = await speakIraqiReply(turn.textAr, audioBase64, audioMimeType);
    setVoiceEngineBadge(outcome);
  }

  function handleClearConversation() {
    cancelPendingAutoListen();
    stopIraqiSpeech();
    setConversation([]);
    setSearchResult(null);
    setVoiceEngineBadge(null);
    void loadInitialListings();
  }

  function handleCarPublished(newCar: RankedCarDto) {
    setAllCars((prev) => [newCar, ...prev]);
    setSearchResult(null);
    setSelectedCar(newCar);
    setActiveTab('results');
    if (Platform.OS !== 'web') {
      Alert.alert(t('تم النشر!', 'Published!'), t('سيارتك الآن معروضة على «سيارتي».', 'Your car is now live on Sayarty.'));
    }
  }

  return (
    <SafeAreaProvider>
      <View style={styles.webBackdrop}>
        <SafeAreaView style={styles.safeArea} edges={['top', 'bottom']}>
          <StatusBar style="dark" />

          {/* Clean Top App Header */}
          <View style={styles.header}>
            <View style={styles.brandGroup}>
              <View style={styles.logoBadge}>
                <Text style={styles.logoText}>{t('سيارتي', 'Sayarty')}</Text>
              </View>
              <View>
                <Text style={styles.appName}>{t('سيارتي · العراق', 'Sayarty · Iraq')}</Text>
                <Text style={styles.statusLine}>
                  {serverOnline === true
                    ? t('● متصل بالمحرك المغلق', '● Connected to Sayarty Engine')
                    : serverOnline === false
                      ? t('○ بانتظار تشغيل الخادم', '○ Server Offline (Check API URL)')
                      : t('جاري الاتصال...', 'Connecting...')}
                </Text>
              </View>
            </View>

            <View style={styles.headerActions}>
              <Pressable
                onPress={() => {
                  const next = !handsFreeEnabled;
                  setHandsFreeEnabled(next);
                  if (!next) cancelPendingAutoListen();
                }}
                style={[styles.autoBtn, handsFreeEnabled && styles.autoBtnActive]}
              >
                <Ionicons
                  name="radio-outline"
                  size={14}
                  color={handsFreeEnabled ? colors.primary : colors.textMuted}
                />
                <Text style={[styles.autoBtnText, handsFreeEnabled && styles.autoBtnTextActive]}>
                  {t('تلقائي', 'Auto')}
                </Text>
              </Pressable>
              <Pressable
                onPress={() => {
                  const next = !voiceReplyEnabled;
                  setVoiceReplyEnabled(next);
                  if (!next) {
                    cancelPendingAutoListen();
                    stopIraqiSpeech();
                  }
                }}
                style={styles.langBtn}
              >
                <Ionicons
                  name={voiceReplyEnabled ? 'volume-high' : 'volume-mute'}
                  size={16}
                  color={voiceReplyEnabled ? colors.primary : colors.textMuted}
                />
              </Pressable>
              <Pressable onPress={() => setLang(lang === 'ar' ? 'en' : 'ar')} style={styles.langBtn}>
                <Text style={styles.langText}>{lang === 'ar' ? 'EN' : 'عربي'}</Text>
              </Pressable>
            </View>
          </View>

          {/* Visible Cross-Platform Error Banner (Alert.alert is a no-op on Web) */}
          {errorBanner && (
            <View style={styles.errorBanner}>
              <Text style={styles.errorBannerText}>{errorBanner}</Text>
              <Pressable onPress={() => setErrorBanner(null)} style={styles.errorClose}>
                <Ionicons name="close" size={16} color={colors.danger} />
              </Pressable>
            </View>
          )}

          {/* Main Active Screen */}
          <View style={styles.body}>
            {selectedCar ? (
              <CarDetailScreen
                lang={lang}
                car={selectedCar}
                sessionId={searchResult?.sessionId}
                onBack={() => setSelectedCar(null)}
              />
            ) : activeTab === 'voice' ? (
              <VoiceHomeScreen
                lang={lang}
                loading={loading}
                serverVoiceAiReady={serverVoiceAiReady}
                handsFreeEnabled={handsFreeEnabled}
                conversation={conversation}
                pendingSpeechPreview={pendingSpeechPreview}
                onVoiceSearch={handleVoiceSearch}
                onReplayTurn={handleReplayTurn}
                onClearConversation={handleClearConversation}
              />
            ) : activeTab === 'results' ? (
              <ResultsScreen
                lang={lang}
                loading={loading}
                serverVoiceAiReady={serverVoiceAiReady}
                handsFreeEnabled={handsFreeEnabled}
                autoListenNonce={autoListenNonce}
                searchResult={searchResult}
                allCars={allCars}
                conversation={conversation}
                pendingSpeechPreview={pendingSpeechPreview}
                onSelectCar={(c) => {
                  cancelPendingAutoListen();
                  stopIraqiSpeech();
                  setSelectedCar(c);
                }}
                onRefine={handleRefine}
                onResetAll={handleClearConversation}
                onReplayTurn={handleReplayTurn}
                voiceEngineBadge={voiceEngineBadge}
              />
            ) : (
              <SellByVoiceScreen
                lang={lang}
                serverVoiceAiReady={serverVoiceAiReady}
                onPublished={handleCarPublished}
              />
            )}
          </View>

          {/* Simple 3-Tab Bottom Navigation */}
          <View style={styles.tabBar}>
            <Pressable
              onPress={() => {
                cancelPendingAutoListen();
                setSelectedCar(null);
                setActiveTab('voice');
              }}
              style={styles.tabItem}
            >
              <Ionicons
                name="mic"
                size={22}
                color={activeTab === 'voice' && !selectedCar ? colors.primary : colors.textMuted}
              />
              <Text
                style={[
                  styles.tabLabel,
                  activeTab === 'voice' && !selectedCar && styles.tabLabelActive,
                ]}
              >
                {t('اسأل سيارتي', 'Voice')}
              </Text>
            </Pressable>

            <Pressable
              onPress={() => {
                setSelectedCar(null);
                setActiveTab('results');
              }}
              style={styles.tabItem}
            >
              <Ionicons
                name="car-outline"
                size={22}
                color={activeTab === 'results' || selectedCar ? colors.primary : colors.textMuted}
              />
              <Text
                style={[
                  styles.tabLabel,
                  (activeTab === 'results' || selectedCar) && styles.tabLabelActive,
                ]}
              >
                {t('السيارات', 'Cars')}
              </Text>
            </Pressable>

            <Pressable
              onPress={() => {
                cancelPendingAutoListen();
                stopIraqiSpeech();
                setSelectedCar(null);
                setActiveTab('sell');
              }}
              style={styles.tabItem}
            >
              <Ionicons
                name="add-circle-outline"
                size={22}
                color={activeTab === 'sell' && !selectedCar ? colors.primary : colors.textMuted}
              />
              <Text
                style={[
                  styles.tabLabel,
                  activeTab === 'sell' && !selectedCar && styles.tabLabelActive,
                ]}
              >
                {t('بيع بصوتك', 'Sell')}
              </Text>
            </Pressable>
          </View>
        </SafeAreaView>
      </View>
    </SafeAreaProvider>
  );
}

const styles = StyleSheet.create({
  webBackdrop: {
    flex: 1,
    backgroundColor: Platform.OS === 'web' ? '#E5ECE9' : colors.bg,
    alignItems: 'center',
  },
  safeArea: {
    flex: 1,
    width: '100%',
    maxWidth: Platform.OS === 'web' ? 430 : undefined,
    backgroundColor: colors.bg,
  },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 14,
    paddingVertical: 11,
    backgroundColor: colors.card,
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
  },
  brandGroup: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 9,
  },
  logoBadge: {
    backgroundColor: colors.primary,
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 12,
  },
  logoText: {
    color: colors.primaryText,
    fontSize: 13,
    fontWeight: '800',
  },
  appName: {
    fontSize: 14,
    fontWeight: '800',
    color: colors.text,
  },
  statusLine: {
    fontSize: 11,
    color: colors.textMuted,
    marginTop: 1,
  },
  headerActions: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
  },
  autoBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 9,
    paddingVertical: 6,
    borderRadius: 10,
  },
  autoBtnActive: {
    backgroundColor: colors.primaryLight,
    borderColor: '#9CD5BE',
  },
  autoBtnText: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.textMuted,
  },
  autoBtnTextActive: {
    color: colors.primary,
  },
  langBtn: {
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 10,
  },
  langText: {
    fontSize: 12,
    fontWeight: '800',
    color: colors.text,
  },
  body: {
    flex: 1,
  },
  errorBanner: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
    backgroundColor: '#FEE2E2',
    borderBottomWidth: 1,
    borderBottomColor: '#FCA5A5',
    paddingHorizontal: 14,
    paddingVertical: 10,
  },
  errorBannerText: {
    flex: 1,
    fontSize: 12,
    fontWeight: '700',
    color: colors.danger,
  },
  errorClose: {
    padding: 4,
  },
  tabBar: {
    flexDirection: 'row',
    backgroundColor: colors.card,
    borderTopWidth: 1,
    borderTopColor: colors.border,
    paddingVertical: 8,
  },
  tabItem: {
    flex: 1,
    alignItems: 'center',
    gap: 3,
  },
  tabLabel: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.textMuted,
  },
  tabLabelActive: {
    color: colors.primary,
    fontWeight: '800',
  },
});
