import React, { useEffect, useState } from 'react';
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
import { AppLang, RankedCarDto, VoiceSearchResponse } from './src/types/sayarty';
import { SpeakOutcome, speakIraqiReply, stopIraqiSpeech, unlockWebAudio } from './src/utils/iraqiSpeaker';

// Enable Arabic RTL support natively for Iraqi users
I18nManager.allowRTL(true);

type TabKey = 'voice' | 'results' | 'sell';

export default function App() {
  const [lang, setLang] = useState<AppLang>('ar');
  const [activeTab, setActiveTab] = useState<TabKey>('voice');
  const [selectedCar, setSelectedCar] = useState<RankedCarDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [allCars, setAllCars] = useState<RankedCarDto[]>([]);
  const [searchResult, setSearchResult] = useState<VoiceSearchResponse | null>(null);
  const [serverOnline, setServerOnline] = useState<boolean | null>(null);
  const [serverVoiceAiReady, setServerVoiceAiReady] = useState(false);
  const [voiceReplyEnabled, setVoiceReplyEnabled] = useState(true);
  const [voiceEngineBadge, setVoiceEngineBadge] = useState<SpeakOutcome | null>(null);
  const [errorBanner, setErrorBanner] = useState<string | null>(null);

  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);

  useEffect(() => {
    void loadInitialListings();
  }, []);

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

  async function handleVoiceSearch(args: {
    transcriptText?: string;
    audioBase64?: string;
    audioMimeType?: string;
  }) {
    unlockWebAudio();
    setErrorBanner(null);
    setLoading(true);
    try {
      const res = await sayartyApi.voiceSearch({
        transcriptText: args.transcriptText ?? null,
        audioBase64: args.audioBase64 ?? null,
        audioMimeType: args.audioMimeType ?? null,
        sessionId: null,
        lang,
      });
      setSearchResult(res);
      setServerOnline(true);
      setSelectedCar(null);
      setActiveTab('results');
      if (voiceReplyEnabled) {
        const outcome = await speakIraqiReply(res.spokenReplyAr, res.spokenAudioBase64, res.spokenAudioMimeType);
        setVoiceEngineBadge(outcome);
      }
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
    } finally {
      setLoading(false);
    }
  }

  async function handleRefine(followUpAr: string) {
    unlockWebAudio();
    setErrorBanner(null);
    setLoading(true);
    try {
      const res = await sayartyApi.voiceRefine({
        transcriptText: followUpAr,
        sessionId: searchResult?.sessionId ?? null,
        lang,
      });
      setSearchResult(res);
      if (voiceReplyEnabled) {
        const outcome = await speakIraqiReply(res.spokenReplyAr, res.spokenAudioBase64, res.spokenAudioMimeType);
        setVoiceEngineBadge(outcome);
      }
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      setErrorBanner(msg);
      if (Platform.OS !== 'web') {
        Alert.alert(t('خطأ', 'Error'), msg);
      }
    } finally {
      setLoading(false);
    }
  }

  function handleCarPublished(newCar: RankedCarDto) {
    setAllCars((prev) => [newCar, ...prev]);
    setSearchResult(null);
    setSelectedCar(newCar);
    setActiveTab('results');
    Alert.alert(t('تم النشر!', 'Published!'), t('سيارتك الآن معروضة على «سيارتي».', 'Your car is now live on Sayarty.'));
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
                const next = !voiceReplyEnabled;
                setVoiceReplyEnabled(next);
                if (!next) stopIraqiSpeech();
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
              onVoiceSearch={handleVoiceSearch}
            />
          ) : activeTab === 'results' ? (
            <ResultsScreen
              lang={lang}
              loading={loading}
              searchResult={searchResult}
              allCars={allCars}
              onSelectCar={(c) => setSelectedCar(c)}
              onRefine={handleRefine}
              onResetAll={() => {
                setSearchResult(null);
                void loadInitialListings();
              }}
              onBackToMic={() => setActiveTab('voice')}
              voiceEngineBadge={voiceEngineBadge}
              onReplayReply={async () => {
                unlockWebAudio();
                if (searchResult) {
                  const outcome = await speakIraqiReply(
                    searchResult.spokenReplyAr,
                    searchResult.spokenAudioBase64,
                    searchResult.spokenAudioMimeType
                  );
                  setVoiceEngineBadge(outcome);
                }
              }}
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
    paddingHorizontal: 16,
    paddingVertical: 12,
    backgroundColor: colors.card,
    borderBottomWidth: 1,
    borderBottomColor: colors.border,
  },
  brandGroup: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  logoBadge: {
    backgroundColor: colors.primary,
    paddingHorizontal: 11,
    paddingVertical: 7,
    borderRadius: 12,
  },
  logoText: {
    color: colors.primaryText,
    fontSize: 13,
    fontWeight: '800',
  },
  appName: {
    fontSize: 15,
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
    gap: 8,
  },
  langBtn: {
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 12,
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
