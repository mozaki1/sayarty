import React, { useEffect, useRef, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  Image,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { resolveMediaUrl } from '../api/sayartyApi';
import { ConversationThread } from '../components/ConversationThread';
import { useBrowserIraqiSpeech } from '../hooks/useBrowserIraqiSpeech';
import { useVoiceRecorder } from '../hooks/useVoiceRecorder';
import { colors } from '../theme/colors';
import { AppLang, ConversationTurn, RankedCarDto, VoiceSearchResponse } from '../types/sayarty';
import { SpeakOutcome, stopIraqiSpeech, unlockWebAudio } from '../utils/iraqiSpeaker';

interface Props {
  lang: AppLang;
  loading: boolean;
  serverVoiceAiReady: boolean;
  handsFreeEnabled: boolean;
  autoListenNonce: number;
  searchResult: VoiceSearchResponse | null;
  allCars: RankedCarDto[];
  conversation: ConversationTurn[];
  pendingSpeechPreview?: string | null;
  voiceEngineBadge: SpeakOutcome | null;
  onSelectCar: (car: RankedCarDto) => void;
  onRefine: (args: {
    transcriptText?: string;
    audioBase64?: string;
    audioMimeType?: string;
    previewText?: string;
  }) => Promise<void>;
  onResetAll: () => void;
  onReplayTurn: (turn: ConversationTurn) => void;
}

export function ResultsScreen({
  lang,
  loading,
  serverVoiceAiReady,
  handsFreeEnabled,
  autoListenNonce,
  searchResult,
  allCars,
  conversation,
  pendingSpeechPreview,
  voiceEngineBadge,
  onSelectCar,
  onRefine,
  onResetAll,
  onReplayTurn,
}: Props) {
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);
  const { isRecording, startRecording, stopAndEncodeBase64, cancelRecording } = useVoiceRecorder();
  const {
    supported: webSpeechSupported,
    isWebListening,
    startWebSpeech,
    stopWebSpeech,
    startLiveCaption,
    stopLiveCaption,
  } = useBrowserIraqiSpeech();
  const [liveCaption, setLiveCaption] = useState('');
  const liveCaptionRef = useRef('');
  const [recordingSec, setRecordingSec] = useState(0);
  const [isAutoListening, setIsAutoListening] = useState(false);
  const lastHandledNonceRef = useRef(autoListenNonce);
  const heardSpeechRef = useRef(false);

  const activeListening = isRecording || isWebListening;
  const useBrowserFallback = Platform.OS === 'web' && !serverVoiceAiReady && webSpeechSupported;

  function updateCaption(text: string) {
    liveCaptionRef.current = text;
    setLiveCaption(text);
  }

  useEffect(() => {
    if (!isRecording) {
      setRecordingSec(0);
      return;
    }
    const timer = setInterval(() => setRecordingSec((s) => s + 1), 1000);
    return () => clearInterval(timer);
  }, [isRecording]);

  // Hands-Free Auto-Listen: automatically opens the mic after Sayarty finishes speaking!
  useEffect(() => {
    if (autoListenNonce <= 0 || autoListenNonce === lastHandledNonceRef.current) return;
    lastHandledNonceRef.current = autoListenNonce;
    if (!handsFreeEnabled || loading || isRecording || isWebListening) return;
    void beginListening(true);
  }, [autoListenNonce]);

  // If user turns off Hands-Free while auto-listening, cleanly stop listening
  useEffect(() => {
    if (!handsFreeEnabled && isAutoListening) {
      stopLiveCaption();
      cancelRecording();
      setIsAutoListening(false);
      updateCaption('');
    }
  }, [handsFreeEnabled]);

  const cars = searchResult ? searchResult.cars : allCars;
  const chips = searchResult
    ? lang === 'ar'
      ? searchResult.understoodChipsAr
      : searchResult.understoodChipsEn
    : [t('كل السيارات المتوفرة', 'All Available Cars')];

  async function beginListening(triggeredAutomatically: boolean) {
    if (loading) return;
    stopIraqiSpeech();
    if (!triggeredAutomatically) unlockWebAudio();

    if (useBrowserFallback) {
      updateCaption('');
      setIsAutoListening(triggeredAutomatically);
      startWebSpeech(
        'ar-IQ',
        (transcript) => {
          setIsAutoListening(false);
          updateCaption('');
          void onRefine({ transcriptText: transcript, previewText: transcript });
        },
        () => {
          setIsAutoListening(false);
          updateCaption('');
        },
        (partial) => updateCaption(partial)
      );
      return;
    }

    updateCaption('');
    heardSpeechRef.current = false;
    setIsAutoListening(triggeredAutomatically);

    try {
      const ok = await startRecording({
        autoStopOnSilence: handsFreeEnabled || triggeredAutomatically,
        silenceMs: 950,
        maxNoSpeechMs: triggeredAutomatically ? 6000 : 7500,
        onSpeechDetected: () => {
          heardSpeechRef.current = true;
        },
        onAutoStop: (audio) => {
          const preview = liveCaptionRef.current.trim() || undefined;
          stopLiveCaption();
          updateCaption('');
          setIsAutoListening(false);
          if (audio) {
            void onRefine({
              audioBase64: audio.base64,
              audioMimeType: audio.mimeType,
              previewText: preview,
            });
          }
        },
      });

      if (!ok) {
        setIsAutoListening(false);
        if (!triggeredAutomatically && Platform.OS !== 'web') {
          Alert.alert(t('صلاحية المايكروفون', 'Mic Permission'), t('يرجى السماح بالمايكروفون.', 'Please allow mic access.'));
        }
        return;
      }
    } catch {
      setIsAutoListening(false);
    }
  }

  async function handleFollowUpMic() {
    if (loading) return;

    if (useBrowserFallback) {
      if (isWebListening) {
        stopWebSpeech();
        setIsAutoListening(false);
        return;
      }
      await beginListening(false);
      return;
    }

    if (!isRecording) {
      await beginListening(false);
      return;
    }

    // If auto-listening and user hadn't started speaking yet, tapping stops/cancels cleanly without empty request
    const previewSnapshot = liveCaptionRef.current.trim() || undefined;
    stopLiveCaption();
    setIsAutoListening(false);
    if (isAutoListening && !heardSpeechRef.current && !previewSnapshot) {
      cancelRecording();
      updateCaption('');
      return;
    }

    const audio = await stopAndEncodeBase64();
    updateCaption('');
    if (audio) {
      await onRefine({
        audioBase64: audio.base64,
        audioMimeType: audio.mimeType,
        previewText: previewSnapshot,
      });
    }
  }

  const headerElement = (
    <View style={styles.listHeader}>
      {/* Live Full Conversation Thread & Understood Filter Chips */}
      <View style={styles.topSection}>
        {conversation.length > 0 || activeListening || loading ? (
          <ConversationThread
            lang={lang}
            turns={conversation}
            liveTranscript={activeListening ? (useBrowserFallback ? liveCaption : null) : pendingSpeechPreview}
            recordingSeconds={isRecording ? recordingSec : undefined}
            isListening={activeListening}
            isAutoListening={isAutoListening}
            isProcessing={loading}
            compact
            onReplayTurn={onReplayTurn}
            onClearConversation={onResetAll}
          />
        ) : (
          <View style={styles.summaryCard}>
            <Text style={[styles.replyText, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
              {t(`أكو ${cars.length} سيارة مفحوصة ومقيّمة حالياً.`, `Showing ${cars.length} ranked Iraqi cars.`)}
            </Text>
          </View>
        )}

        {searchResult && voiceEngineBadge === 'autoplay-blocked' && (
          <Text style={styles.voiceSourceLabel}>
            {t('🔊 اضغط «اسمع بالعراقي» داخل المحادثة لسماع الرد', '🔊 Tap "Replay Iraqi" in the chat to hear the reply')}
          </Text>
        )}

        <View style={styles.chipWrap}>
          {chips.map((ch, idx) => (
            <View key={idx} style={styles.chip}>
              <Text style={styles.chipText}>{ch}</Text>
            </View>
          ))}
        </View>
      </View>

      {/* Inline Voice Follow-Up Mic + One-Tap Iraqi Refinement Bar */}
      <ScrollView
        horizontal
        showsHorizontalScrollIndicator={false}
        style={styles.refineBar}
        contentContainerStyle={styles.refineRow}
      >
        <Pressable
          onPress={handleFollowUpMic}
          disabled={loading}
          style={[styles.refinePrimary, activeListening && styles.refineRecording]}
        >
          <Ionicons name={activeListening ? 'stop' : 'mic'} size={14} color={colors.primaryText} />
          <Text style={styles.refinePrimaryText}>
            {activeListening
              ? isAutoListening
                ? t('أسمعك الآن... إيقاف ⏹', 'Listening... Stop ⏹')
                : t('إيقاف وإرسال ⏹', 'Stop & Send ⏹')
              : t('احچي متابعة', 'Speak Follow-Up')}
          </Text>
        </Pressable>
        <Pressable
          disabled={loading}
          onPress={() => onRefine({ transcriptText: 'ماكو أرخص شوية؟', previewText: 'ماكو أرخص شوية؟' })}
          style={styles.refineChip}
        >
          <Text style={styles.refineChipText}>{t('«ماكو أرخص شوية؟»', '"Any cheaper?"')}</Text>
        </Pressable>
        <Pressable
          disabled={loading}
          onPress={() => onRefine({ transcriptText: 'أكو بيها مجال؟', previewText: 'أكو بيها مجال؟' })}
          style={styles.refineChip}
        >
          <Text style={styles.refineChipText}>{t('«أكو بيها مجال؟»', '"Negotiable?"')}</Text>
        </Pressable>
        <Pressable
          disabled={loading}
          onPress={() => onRefine({ transcriptText: 'بس لون أبيض', previewText: 'بس لون أبيض' })}
          style={styles.refineChip}
        >
          <Text style={styles.refineChipText}>{t('«بس أبيض»', '"White only"')}</Text>
        </Pressable>
      </ScrollView>
    </View>
  );

  return (
    <View style={styles.root}>
      {loading && cars.length === 0 ? (
        <View style={styles.root}>
          <View style={styles.loadingHeaderPad}>{headerElement}</View>
          <View style={styles.centerBox}>
            <ActivityIndicator size="large" color={colors.primary} />
          </View>
        </View>
      ) : (
        <FlatList
          data={cars}
          keyExtractor={(item) => item.id}
          ListHeaderComponent={headerElement}
          contentContainerStyle={styles.listContent}
          renderItem={({ item }) => {
            const thumbUri = resolveMediaUrl(item.photoUrls?.[0]);
            const photoCount = item.photoUrls?.length ?? 0;
            return (
            <Pressable onPress={() => onSelectCar(item)} style={styles.carCard}>
              <View style={styles.carMainRow}>
                <View style={styles.carThumbBox}>
                  {thumbUri ? (
                    <Image source={{ uri: thumbUri }} style={styles.carThumbImg} resizeMode="cover" />
                  ) : (
                    <Ionicons name="car-sport-outline" size={32} color={colors.primary} />
                  )}
                  <View style={styles.yearBadge}>
                    <Text style={styles.yearBadgeText}>{item.year}</Text>
                  </View>
                  {photoCount > 1 && (
                    <View style={styles.photoCountBadge}>
                      <Ionicons name="images-outline" size={10} color="#FFFFFF" />
                      <Text style={styles.photoCountText}>{photoCount}</Text>
                    </View>
                  )}
                </View>

                <View style={styles.carInfo}>
                  <View style={styles.titlePriceRow}>
                    <Text style={styles.carTitle} numberOfLines={1}>
                      {t(`${item.makeAr} ${item.modelAr}`, `${item.makeEn} ${item.modelEn}`)}
                    </Text>
                    <Text style={styles.priceUsd}>${item.priceUsd.toLocaleString()}</Text>
                  </View>

                  <View style={styles.subPriceRow}>
                    <Text style={styles.priceIraqi}>{t(item.priceIraqiAr, item.priceIraqiEn)}</Text>
                    <View
                      style={[
                        styles.dealBadge,
                        item.dealBadgeKey === 'loqta' ? styles.dealLoqta : styles.dealFair,
                      ]}
                    >
                      <Text
                        style={[
                          styles.dealBadgeText,
                          { color: item.dealBadgeKey === 'loqta' ? colors.loqta : colors.primary },
                        ]}
                      >
                        {t(item.dealBadgeAr, item.dealBadgeEn)}
                      </Text>
                    </View>
                  </View>

                  <View style={styles.tagsRow}>
                    <View style={styles.tagGreen}>
                      <Text style={styles.tagGreenText}>{t(item.paintAr, item.paintEn)}</Text>
                    </View>
                    <View style={styles.tagNeutral}>
                      <Text style={styles.tagNeutralText}>{t(item.plateAr, item.plateEn)}</Text>
                    </View>
                    {item.isNegotiable && (
                      <View style={styles.tagNeutral}>
                        <Text style={styles.tagNeutralText}>{t('بيها مجال', 'Negotiable')}</Text>
                      </View>
                    )}
                  </View>
                </View>
              </View>

              <View style={styles.carFooter}>
                <Text style={styles.showroomText} numberOfLines={1}>
                  {t(item.showroom.nameAr, item.showroom.nameEn)}
                </Text>
                <Text style={styles.cleanScoreText}>
                  {t(`نظافة ${item.cleanlinessScore}/100`, `Clean ${item.cleanlinessScore}/100`)}
                </Text>
              </View>
            </Pressable>
            );
          }}
        />
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  loadingHeaderPad: {
    paddingHorizontal: 16,
  },
  listHeader: {
    gap: 10,
    marginBottom: 4,
  },
  topSection: {
    marginTop: 10,
    gap: 8,
  },
  summaryCard: {
    padding: 14,
    borderRadius: 18,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
  },
  replyText: {
    fontSize: 13,
    fontWeight: '700',
    color: colors.text,
    lineHeight: 20,
  },
  voiceSourceLabel: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.primary,
    paddingHorizontal: 4,
  },
  chipWrap: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
  },
  chip: {
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 999,
  },
  chipText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.primary,
  },
  refineBar: {
    flexGrow: 0,
    flexShrink: 0,
    minHeight: 40,
  },
  refineRow: {
    paddingVertical: 4,
    gap: 8,
    alignItems: 'center',
  },
  refinePrimary: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    backgroundColor: colors.primary,
    paddingHorizontal: 12,
    paddingVertical: 7,
    borderRadius: 999,
  },
  refineRecording: {
    backgroundColor: colors.danger,
  },
  refinePrimaryText: {
    fontSize: 12,
    fontWeight: '700',
    color: colors.primaryText,
  },
  refineChip: {
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 12,
    paddingVertical: 7,
    borderRadius: 999,
  },
  refineChipText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.text,
  },
  centerBox: { flex: 1, justifyContent: 'center', alignItems: 'center' },
  listContent: { paddingHorizontal: 16, paddingBottom: 24, gap: 12 },
  carCard: {
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    overflow: 'hidden',
  },
  carMainRow: {
    flexDirection: 'row',
    padding: 13,
    gap: 12,
    alignItems: 'center',
  },
  carThumbBox: {
    width: 102,
    height: 78,
    borderRadius: 14,
    backgroundColor: colors.surfaceAlt,
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
    position: 'relative',
  },
  carThumbImg: {
    width: '100%',
    height: '100%',
  },
  yearBadge: {
    position: 'absolute',
    bottom: 4,
    left: 4,
    backgroundColor: 'rgba(15, 23, 42, 0.78)',
    paddingHorizontal: 6,
    paddingVertical: 1,
    borderRadius: 6,
  },
  yearBadgeText: {
    fontSize: 10,
    fontWeight: '800',
    color: '#FFFFFF',
  },
  photoCountBadge: {
    position: 'absolute',
    top: 4,
    right: 4,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 3,
    backgroundColor: 'rgba(15, 23, 42, 0.78)',
    paddingHorizontal: 5,
    paddingVertical: 2,
    borderRadius: 6,
  },
  photoCountText: {
    fontSize: 10,
    fontWeight: '800',
    color: '#FFFFFF',
  },
  carInfo: { flex: 1, gap: 5 },
  titlePriceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 8,
  },
  carTitle: {
    flex: 1,
    fontSize: 15,
    fontWeight: '800',
    color: colors.text,
  },
  priceUsd: {
    fontSize: 15,
    fontWeight: '800',
    color: colors.primary,
  },
  subPriceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 6,
  },
  priceIraqi: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.textMuted,
  },
  dealBadge: {
    paddingHorizontal: 8,
    paddingVertical: 2,
    borderRadius: 999,
  },
  dealLoqta: { backgroundColor: colors.loqtaBg },
  dealFair: { backgroundColor: colors.primaryLight },
  dealBadgeText: { fontSize: 12, fontWeight: '700' },
  tagsRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 6, marginTop: 2 },
  tagGreen: {
    backgroundColor: colors.successBg,
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 8,
  },
  tagGreenText: { fontSize: 12, fontWeight: '600', color: colors.success },
  tagNeutral: {
    backgroundColor: colors.surfaceAlt,
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 8,
  },
  tagNeutralText: { fontSize: 12, color: colors.text },
  carFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 10,
    backgroundColor: colors.surfaceAlt,
    paddingHorizontal: 13,
    paddingVertical: 8,
    borderTopWidth: 1,
    borderTopColor: colors.border,
  },
  showroomText: { flex: 1, fontSize: 12, color: colors.textMuted },
  cleanScoreText: { fontSize: 12, fontWeight: '700', color: colors.text },
});
