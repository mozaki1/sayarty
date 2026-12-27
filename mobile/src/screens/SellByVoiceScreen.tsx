import React, { useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Image,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as ImagePicker from 'expo-image-picker';
import { sayartyApi } from '../api/sayartyApi';
import { useBrowserIraqiSpeech } from '../hooks/useBrowserIraqiSpeech';
import { useVoiceRecorder } from '../hooks/useVoiceRecorder';
import { colors } from '../theme/colors';
import { AppLang, RankedCarDto, VoiceListingDraftResponse } from '../types/sayarty';
import { speakIraqiReply, stopIraqiSpeech, unlockWebAudio } from '../utils/iraqiSpeaker';

interface Props {
  lang: AppLang;
  serverVoiceAiReady: boolean;
  onPublished: (newCar: RankedCarDto) => void;
}

const SAMPLE_DEALER_SPEECH =
  'سانتافي 2022 رمادي، وارد خليجي، ماشية 35 ألف، بدون صبغ، رقم بغداد، السعر 3 شدات و 20 ورقة وبيها مجال';

export function SellByVoiceScreen({ lang, serverVoiceAiReady, onPublished }: Props) {
  const { isRecording, startRecording, stopAndEncodeBase64 } = useVoiceRecorder();
  const { supported: webSpeechSupported, isWebListening, startWebSpeech, stopWebSpeech } = useBrowserIraqiSpeech();
  const [photos, setPhotos] = useState<string[]>([]);
  const [showroomNameAr, setShowroomNameAr] = useState('معرض أبو زينب — بغداد');
  const [dealerPhone, setDealerPhone] = useState('+9647701234567');
  const [loading, setLoading] = useState(false);
  const [recordingSec, setRecordingSec] = useState(0);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [draft, setDraft] = useState<VoiceListingDraftResponse | null>(null);
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);

  const activeListening = isRecording || isWebListening;
  const useBrowserFallback = Platform.OS === 'web' && !serverVoiceAiReady && webSpeechSupported;

  useEffect(() => {
    if (!isRecording) {
      setRecordingSec(0);
      return;
    }
    const timer = setInterval(() => setRecordingSec((s) => s + 1), 1000);
    return () => clearInterval(timer);
  }, [isRecording]);

  function showError(msg: string) {
    setStatusMessage(msg);
    if (Platform.OS !== 'web') {
      Alert.alert(t('تنبيه', 'Notice'), msg);
    }
  }

  async function pickPhotos() {
    setStatusMessage(null);
    const res = await ImagePicker.launchImageLibraryAsync({
      mediaTypes: ['images'],
      allowsMultipleSelection: true,
      selectionLimit: 4,
      quality: 0.55,
      base64: true,
    });
    if (!res.canceled) {
      const encoded = res.assets
        .slice(0, 4)
        .map((a) => (a.base64 ? `data:${a.mimeType || 'image/jpeg'};base64,${a.base64}` : a.uri));
      setPhotos(encoded);
    }
  }

  async function submitRecordedAudio(base64: string, mimeType: string) {
    setLoading(true);
    setStatusMessage(null);
    try {
      const extracted = await sayartyApi.createVoiceListingDraft({
        audioBase64: base64,
        audioMimeType: mimeType,
        showroomNameAr: showroomNameAr.trim() || 'معرض أبو زينب — بغداد',
        dealerPhone: dealerPhone.trim() || '+9647701234567',
      });
      setDraft(extracted);
    } catch (err) {
      showError(err instanceof Error ? err.message : String(err));
    } finally {
      setLoading(false);
    }
  }

  async function handleMicPress() {
    if (loading) return;
    stopIraqiSpeech();
    unlockWebAudio();
    setStatusMessage(null);

    if (useBrowserFallback) {
      if (isWebListening) {
        stopWebSpeech();
        return;
      }
      startWebSpeech(
        'ar-IQ',
        async (transcript) => {
          setLoading(true);
          try {
            const extracted = await sayartyApi.createVoiceListingDraft({
              transcriptText: transcript,
              showroomNameAr: showroomNameAr.trim() || 'معرض أبو زينب — بغداد',
              dealerPhone: dealerPhone.trim() || '+9647701234567',
            });
            setDraft(extracted);
          } catch (err) {
            showError(err instanceof Error ? err.message : String(err));
          } finally {
            setLoading(false);
          }
        },
        (errMsg) => showError(errMsg)
      );
      return;
    }

    if (!isRecording) {
      try {
        const ok = await startRecording({
          autoStopOnSilence: true,
          silenceMs: 1400,
          maxNoSpeechMs: 10000,
          onAutoStop: (audio) => {
            if (audio) {
              void submitRecordedAudio(audio.base64, audio.mimeType);
            }
          },
        });
        if (!ok) {
          showError(t('يرجى السماح بالمايكروفون لوصف السيارة بصوتك.', 'Please enable microphone access to describe your car.'));
        }
      } catch (err) {
        showError(err instanceof Error ? err.message : String(err));
      }
      return;
    }

    const audio = await stopAndEncodeBase64();
    if (audio) {
      await submitRecordedAudio(audio.base64, audio.mimeType);
    }
  }

  async function handleSampleExtract() {
    unlockWebAudio();
    setLoading(true);
    setStatusMessage(null);
    try {
      const extracted = await sayartyApi.createVoiceListingDraft({
        transcriptText: SAMPLE_DEALER_SPEECH,
        showroomNameAr: showroomNameAr.trim() || 'معرض أبو زينب — بغداد',
        dealerPhone: dealerPhone.trim() || '+9647701234567',
      });
      setDraft(extracted);
    } catch (err) {
      showError(err instanceof Error ? err.message : String(err));
    } finally {
      setLoading(false);
    }
  }

  async function handlePublish() {
    if (!draft) return;
    unlockWebAudio();
    setLoading(true);
    setStatusMessage(null);
    try {
      const published = await sayartyApi.publishListing({
        draftId: draft.draftId,
        makeKey: draft.makeKey,
        modelKey: draft.modelKey,
        year: draft.year,
        colorKey: draft.colorKey,
        priceUsd: draft.priceUsd > 0 ? draft.priceUsd : 25000,
        importSpec: draft.importSpec,
        plateCityKey: draft.plateCityKey,
        mileageKm: draft.mileageKm,
        paintStatus: draft.paintStatus,
        isNegotiable: draft.isNegotiable,
        acceptsTradeIn: draft.acceptsTradeIn,
        chassisClean: true,
        airbagsIntact: true,
        floodFree: true,
        showroomNameAr: showroomNameAr.trim() || 'معرض أبو زينب — بغداد',
        dealerPhone: dealerPhone.trim() || '+9647701234567',
        photoDataUrls: photos.length > 0 ? photos : null,
      });

      const congratsAr = `مبروك خويه! تم نشر ${published.makeAr} ${published.modelAr} موديل ${published.year} على سيارتي وهسه جاهزة للمشترين.`;
      setDraft(null);
      setPhotos([]);
      onPublished(published);

      // Play warm Baghdadi confirmation in background
      void sayartyApi
        .speakIraqi(congratsAr)
        .then((spoken) => speakIraqiReply(congratsAr, spoken.audioBase64, spoken.mimeType))
        .catch(() => {});
    } catch (err) {
      showError(err instanceof Error ? err.message : String(err));
    } finally {
      setLoading(false);
    }
  }

  return (
    <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
      <View style={styles.header}>
        <View style={styles.tag}>
          <Text style={styles.tagText}>{t('للمعارض والمواطنين · بدون كتابة', 'For Showrooms & Sellers · Zero Typing')}</Text>
        </View>
        <Text style={styles.title}>{t('اعرض سيارتك بـ 15 ثانية بصوتك', 'List Your Car in 15 Seconds by Voice')}</Text>
      </View>

      {statusMessage && (
        <View style={styles.errorBox}>
          <Text style={styles.errorText}>{statusMessage}</Text>
        </View>
      )}

      {/* Showroom Identity Card */}
      <View style={styles.stepCard}>
        <Text style={[styles.stepTitle, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
          {t('بيانات المعرض أو البائع', 'Showroom / Seller Details')}
        </Text>
        <View style={styles.fieldRow}>
          <TextInput
            value={showroomNameAr}
            onChangeText={setShowroomNameAr}
            placeholder={t('اسم المعرض (مثلاً: معرض أبو زينب — بغداد)', 'Showroom name')}
            placeholderTextColor={colors.textMuted}
            style={[styles.input, { textAlign: lang === 'ar' ? 'right' : 'left' }]}
          />
          <TextInput
            value={dealerPhone}
            onChangeText={setDealerPhone}
            placeholder="+964770..."
            placeholderTextColor={colors.textMuted}
            keyboardType="phone-pad"
            style={styles.input}
          />
        </View>
      </View>

      {/* Step 1: Real Photos */}
      <Pressable onPress={pickPhotos} style={styles.stepCard}>
        <View style={styles.stepRow}>
          <View style={styles.stepIcon}>
            <Ionicons name="camera-outline" size={22} color={colors.primary} />
          </View>
          <View style={{ flex: 1 }}>
            <Text style={styles.stepTitle}>{t('1. اختر صور السيارة (حتى 4 صور)', '1. Select Car Photos (Up to 4)')}</Text>
            <Text style={styles.stepSub}>
              {photos.length > 0
                ? t(`✓ تم اختيار ${photos.length} صور وستظهر مباشرة بالإعلان`, `✓ ${photos.length} photos ready for your listing`)
                : t('اضغط لاختيار صور حقيقية (أو تستخدم صورة افتراضية نظيفة)', 'Tap to attach real photos (or use clean showroom default)')}
            </Text>
          </View>
          <Ionicons name="chevron-back" size={18} color={colors.textMuted} />
        </View>
        {photos.length > 0 && (
          <View style={styles.photoStrip}>
            {photos.map((uri, i) => (
              <Image key={i} source={{ uri }} style={styles.thumb} />
            ))}
          </View>
        )}
      </Pressable>

      {/* Step 2: 15-Sec Voice Recording */}
      <View style={styles.voiceBox}>
        <Text style={styles.stepTitle}>{t('2. اضغط واحچي مواصفات السيارة بالعراقي', '2. Tap & Describe Your Car in Iraqi')}</Text>
        <Pressable
          onPress={handleMicPress}
          disabled={loading}
          style={[styles.micBtn, activeListening && { backgroundColor: colors.danger }]}
        >
          {loading ? (
            <ActivityIndicator color={colors.primaryText} />
          ) : (
            <Ionicons name={activeListening ? 'stop' : 'mic'} size={30} color={colors.primaryText} />
          )}
        </Pressable>
        <Text style={[styles.sampleQuote, activeListening && { color: colors.danger, fontWeight: '700' }]}>
          {activeListening
            ? t(
                `● جاري تسجيل وصف السيارة... (0:${String(recordingSec).padStart(2, '0')}) — من تخلص اسكت ثانية أو اضغط إيقاف`,
                `● Recording specs... (0:${String(recordingSec).padStart(2, '0')}) — pause when done or tap Stop`
              )
            : t(`مثال: «${SAMPLE_DEALER_SPEECH}»`, `Example: "${SAMPLE_DEALER_SPEECH}"`)}
        </Text>
        <Pressable onPress={handleSampleExtract} disabled={loading} style={styles.tryBtn}>
          <Text style={styles.tryBtnText}>{t('جرّب تعبئة الإعلان تلقائياً الآن', 'Test Instant Auto-Fill Now')}</Text>
        </Pressable>
      </View>

      {/* Auto-Filled Draft Preview */}
      {draft && (
        <View style={styles.draftCard}>
          <View style={styles.draftHeader}>
            <Text style={styles.draftTitle}>✓ {t('تم استخراج المواصفات تلقائياً:', 'Auto-Filled by Sayarty Engine:')}</Text>
            <Text style={styles.draftPrice}>${draft.priceUsd.toLocaleString()}</Text>
          </View>
          {draft.transcriptAr ? (
            <Text style={styles.transcriptQuote}>«{draft.transcriptAr}»</Text>
          ) : null}
          <Text style={styles.draftLine}>
            {t('السيارة:', 'Car:')} {draft.makeAr} {draft.modelAr} {draft.year} · {draft.colorAr}
          </Text>
          <Text style={styles.draftLine}>
            {t('السعر العراقي:', 'Iraqi Price:')} {draft.priceIraqiAr} ({draft.previewDealBadgeAr})
          </Text>
          <Text style={styles.draftLine}>
            {t('اللوحة والعداد:', 'Plate & Mileage:')} {draft.plateAr} · {draft.mileageKm.toLocaleString()} كم
          </Text>
          <Text style={styles.draftLine}>
            {t('مقياس النظافة المبدئي:', 'Cleanliness Preview:')} {draft.previewCleanlinessScore}/100
          </Text>

          <Pressable onPress={handlePublish} disabled={loading} style={styles.publishBtn}>
            <Text style={styles.publishBtnText}>{t('نشر الإعلان على سيارتي بضغطة واحدة', 'Publish on Sayarty in 1 Tap')}</Text>
          </Pressable>
        </View>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { padding: 16, gap: 14, paddingBottom: 30 },
  header: { alignItems: 'center', gap: 6 },
  tag: { backgroundColor: colors.loqtaBg, paddingHorizontal: 12, paddingVertical: 5, borderRadius: 999 },
  tagText: { fontSize: 12, fontWeight: '700', color: colors.loqta },
  title: { fontSize: 18, fontWeight: '800', color: colors.text, textAlign: 'center' },
  errorBox: {
    backgroundColor: '#FEE2E2',
    borderWidth: 1,
    borderColor: '#FCA5A5',
    borderRadius: 12,
    padding: 10,
  },
  errorText: { fontSize: 12, fontWeight: '700', color: colors.danger, textAlign: 'center' },
  stepCard: {
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 14,
    gap: 10,
  },
  fieldRow: { gap: 8 },
  input: {
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 12,
    paddingHorizontal: 12,
    paddingVertical: 10,
    fontSize: 13,
    color: colors.text,
  },
  stepRow: { flexDirection: 'row', alignItems: 'center', gap: 12 },
  stepIcon: {
    width: 44,
    height: 44,
    borderRadius: 12,
    backgroundColor: colors.primaryLight,
    alignItems: 'center',
    justifyContent: 'center',
  },
  stepTitle: { fontSize: 14, fontWeight: '700', color: colors.text },
  stepSub: { fontSize: 12, color: colors.textMuted, marginTop: 2 },
  photoStrip: { flexDirection: 'row', gap: 8 },
  thumb: { width: 64, height: 48, borderRadius: 10 },
  voiceBox: {
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 18,
    alignItems: 'center',
    gap: 12,
  },
  micBtn: {
    width: 72,
    height: 72,
    borderRadius: 36,
    backgroundColor: colors.primary,
    alignItems: 'center',
    justifyContent: 'center',
  },
  sampleQuote: { fontSize: 12, color: colors.textMuted, textAlign: 'center', lineHeight: 19 },
  tryBtn: {
    paddingHorizontal: 14,
    paddingVertical: 9,
    borderRadius: 12,
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
  },
  tryBtnText: { fontSize: 12, fontWeight: '700', color: colors.primary },
  draftCard: {
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 2,
    borderColor: colors.primary,
    padding: 15,
    gap: 8,
  },
  draftHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  draftTitle: { fontSize: 13, fontWeight: '800', color: colors.primary },
  draftPrice: { fontSize: 16, fontWeight: '800', color: colors.text },
  transcriptQuote: {
    fontSize: 12,
    color: colors.textMuted,
    backgroundColor: colors.surfaceAlt,
    padding: 8,
    borderRadius: 10,
    textAlign: 'right',
  },
  draftLine: { fontSize: 13, color: colors.text },
  publishBtn: {
    marginTop: 6,
    backgroundColor: colors.primary,
    paddingVertical: 13,
    borderRadius: 14,
    alignItems: 'center',
  },
  publishBtnText: { fontSize: 14, fontWeight: '800', color: colors.primaryText },
});
