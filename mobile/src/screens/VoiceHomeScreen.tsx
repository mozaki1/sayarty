import React, { useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useBrowserIraqiSpeech } from '../hooks/useBrowserIraqiSpeech';
import { useVoiceRecorder } from '../hooks/useVoiceRecorder';
import { colors } from '../theme/colors';
import { AppLang } from '../types/sayarty';
import { unlockWebAudio } from '../utils/iraqiSpeaker';

interface Props {
  lang: AppLang;
  loading: boolean;
  serverVoiceAiReady: boolean;
  onVoiceSearch: (args: { transcriptText?: string; audioBase64?: string; audioMimeType?: string }) => Promise<void>;
}

const IRAQI_EXAMPLES = [
  {
    ar: 'أكو توسان أو سبورتج 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟',
    en: 'Akow a white 2021 Tucson or Sportage, zero paint, Baghdad plate, under 2.5 Shadda?',
  },
  {
    ar: 'أكو مونيكا 2020 خليجي، بدون صبغ، جوة 6 شدات وبيها مجال؟',
    en: 'Akow a 2020 GCC Land Cruiser (Monica), zero paint, under 6 Shadda, negotiable?',
  },
  {
    ar: 'أكو سيارة عائلية تصرف قليل بنزين، بحدود شدة ونص؟',
    en: 'Akow a fuel-efficient family car around 1.5 Shadda ($15,000)?',
  },
];

export function VoiceHomeScreen({ lang, loading, serverVoiceAiReady, onVoiceSearch }: Props) {
  const { isRecording, startRecording, stopAndEncodeBase64 } = useVoiceRecorder();
  const { supported: webSpeechSupported, isWebListening, startWebSpeech, stopWebSpeech } = useBrowserIraqiSpeech();
  const [typedQuery, setTypedQuery] = useState('');
  const [voiceLang, setVoiceLang] = useState<'ar-IQ' | 'en-US'>('ar-IQ');
  const [voiceNote, setVoiceNote] = useState<string | null>(null);
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);

  const activeListening = isRecording || isWebListening;
  const useBrowserFallback = Platform.OS === 'web' && !serverVoiceAiReady && webSpeechSupported;

  async function handleMicPress() {
    if (loading) return;
    unlockWebAudio();
    setVoiceNote(null);

    // Instant zero-key Iraqi Arabic (ar-IQ) mic on Chrome/Edge when GEMINI_API_KEY isn't set yet
    if (useBrowserFallback) {
      if (isWebListening) {
        stopWebSpeech();
        return;
      }
      startWebSpeech(
        voiceLang,
        (transcript) => {
          setTypedQuery(transcript);
          setVoiceNote(t(`سمعتك: «${transcript}»`, `Heard: "${transcript}"`));
          void onVoiceSearch({ transcriptText: transcript });
        },
        (errMsg) => {
          setVoiceNote(errMsg);
        }
      );
      return;
    }

    if (!isRecording) {
      try {
        const ok = await startRecording();
        if (!ok) {
          const msg = t('يرجى السماح بالمايكروفون للبحث بصوتك بالعراقي.', 'Please allow microphone access to search by Iraqi voice.');
          setVoiceNote(msg);
          if (Platform.OS !== 'web') {
            Alert.alert(t('صلاحية المايكروفون', 'Microphone Permission'), msg);
          }
        }
      } catch (err) {
        const msg = err instanceof Error ? err.message : String(err);
        setVoiceNote(msg);
        if (Platform.OS !== 'web') Alert.alert(t('تنبيه', 'Notice'), msg);
      }
      return;
    }

    try {
      const audio = await stopAndEncodeBase64();
      if (audio) {
        await onVoiceSearch({ audioBase64: audio.base64, audioMimeType: audio.mimeType });
      } else {
        setVoiceNote(t('ما تم التقاط صوت — اضغط المايك واحچي ثانية أو ثانيتين ثم اضغط إيقاف.', 'No audio captured — tap Mic, speak 1–2s, then tap Stop.'));
      }
    } catch (err) {
      const msg = err instanceof Error ? err.message : String(err);
      setVoiceNote(msg);
      if (Platform.OS !== 'web') Alert.alert(t('خطأ بالصوت', 'Voice Error'), msg);
    }
  }

  async function handleTypedSubmit() {
    unlockWebAudio();
    const trimmed = typedQuery.trim();
    if (!trimmed || loading) return;
    await onVoiceSearch({ transcriptText: trimmed });
  }

  return (
    <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
      <View style={styles.pill}>
        <Text style={styles.pillText}>{t('احچي بالعراقي، تلكة سيارتك!', 'Speak Iraqi, Find Your Car!')}</Text>
      </View>

      <Text style={styles.heading}>{t('اسأل «سيارتي» بصوتك', 'Ask "Sayarty" by Voice')}</Text>
      <Text style={styles.subheading}>
        {t(
          'يفهم الشدة والورقة والوارد والصبغ — بدون فلاتر ولا تعب',
          'Understands Shadda, Waraqa, GCC/US spec & paint — zero dropdowns'
        )}
      </Text>

      {/* Big Hero Microphone Button */}
      <Pressable
        onPress={handleMicPress}
        disabled={loading}
        style={({ pressed }) => [
          styles.micButton,
          activeListening && styles.micButtonRecording,
          pressed && { opacity: 0.9 },
        ]}
      >
        {loading ? (
          <ActivityIndicator size="large" color={colors.primaryText} />
        ) : (
          <Ionicons name={activeListening ? 'stop' : 'mic'} size={42} color={colors.primaryText} />
        )}
      </Pressable>

      <Text style={[styles.micHint, activeListening && { color: colors.danger }]}>
        {loading
          ? t('جاري البحث في محرك «سيارتي»...', 'Searching Sayarty closed engine...')
          : activeListening
            ? useBrowserFallback
              ? t('أسمعك الآن... احچي بالعراقي!', 'Listening now... speak in Iraqi!')
              : t('جاري التسجيل... احچي بالعراقي وبعدها اضغط إيقاف ⏹', 'Recording... speak in Iraqi, then tap Stop ⏹')
            : useBrowserFallback
              ? voiceLang === 'ar-IQ'
                ? t('المايك مضبوط على العراقي (ar-IQ) — اضغط واحچي!', 'Mic set to Iraqi Arabic (ar-IQ) — tap & speak!')
                : t('المايك مضبوط على الإنكليزي (en-US) — اضغط واحچي!', 'Mic set to English (en-US) — tap & speak!')
              : t('المايك الذكي (Gemini العراقي) جاهز — اضغط واحچي ثم اضغط إيقاف', 'Gemini Iraqi Mic ready — tap, speak, then tap Stop')}
      </Text>
      {useBrowserFallback && (
        <Pressable
          onPress={() => setVoiceLang(voiceLang === 'ar-IQ' ? 'en-US' : 'ar-IQ')}
          style={styles.voiceLangPill}
        >
          <Text style={styles.voiceLangText}>
            {voiceLang === 'ar-IQ'
              ? t('لغة المايك: عراقي (ar-IQ) · اضغط للتبديل', 'Voice Mic: Iraqi Arabic (ar-IQ) · Tap to switch')
              : t('لغة المايك: English (en-US) · اضغط للعراقي', 'Voice Mic: English (en-US) · Tap for Iraqi')}
          </Text>
        </Pressable>
      )}
      {voiceNote && <Text style={styles.voiceNoteText}>{voiceNote}</Text>}

      {/* Quick Iraqi Text Fallback (handy for quiet places or rapid testing) */}
      <View style={styles.inputRow}>
        <TextInput
          value={typedQuery}
          onChangeText={setTypedQuery}
          placeholder={t('أو اكتب بالعراقي: أكو توسان 2021 رقم بغداد...', 'Or type in Iraqi: Akow 2021 Tucson Baghdad...')}
          placeholderTextColor={colors.textMuted}
          style={[styles.input, { textAlign: lang === 'ar' ? 'right' : 'left' }]}
          returnKeyType="search"
          onSubmitEditing={handleTypedSubmit}
        />
        <Pressable onPress={handleTypedSubmit} disabled={loading} style={styles.sendBtn}>
          <Ionicons name="search" size={20} color={colors.primaryText} />
        </Pressable>
      </View>

      {/* 3 Tap-to-Try Authentic Iraqi Examples */}
      <View style={styles.examplesBox}>
        <Text style={[styles.examplesHeader, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
          {t('جرّب تكول لـ «سيارتي»:', 'Try asking Sayarty:')}
        </Text>
        {IRAQI_EXAMPLES.map((ex, i) => (
          <Pressable
            key={i}
            disabled={loading}
            onPress={() => {
              unlockWebAudio();
              void onVoiceSearch({ transcriptText: ex.ar });
            }}
            style={({ pressed }) => [styles.exampleCard, pressed && { backgroundColor: colors.primaryLight }]}
          >
            <Ionicons name="mic-outline" size={18} color={colors.primary} style={{ marginTop: 2 }} />
            <Text style={[styles.exampleText, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
              {t(`«${ex.ar}»`, `"${ex.en}"`)}
            </Text>
          </Pressable>
        ))}
      </View>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    padding: 20,
    alignItems: 'center',
    gap: 12,
  },
  pill: {
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 14,
    paddingVertical: 6,
    borderRadius: 999,
    marginTop: 4,
  },
  pillText: {
    color: colors.primary,
    fontSize: 13,
    fontWeight: '700',
  },
  heading: {
    fontSize: 23,
    fontWeight: '800',
    color: colors.text,
    textAlign: 'center',
  },
  subheading: {
    fontSize: 13,
    color: colors.textMuted,
    textAlign: 'center',
    lineHeight: 20,
  },
  micButton: {
    width: 104,
    height: 104,
    borderRadius: 52,
    backgroundColor: colors.primary,
    alignItems: 'center',
    justifyContent: 'center',
    marginVertical: 10,
    shadowColor: '#000',
    shadowOpacity: 0.18,
    shadowRadius: 12,
    shadowOffset: { width: 0, height: 6 },
    elevation: 6,
  },
  micButtonRecording: {
    backgroundColor: colors.danger,
  },
  micHint: {
    fontSize: 13,
    fontWeight: '600',
    color: colors.textMuted,
  },
  voiceNoteText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.primary,
    textAlign: 'center',
  },
  voiceLangPill: {
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 12,
    paddingVertical: 5,
    borderRadius: 999,
  },
  voiceLangText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.textMuted,
  },
  inputRow: {
    width: '100%',
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    marginTop: 6,
  },
  input: {
    flex: 1,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 14,
    paddingHorizontal: 14,
    paddingVertical: 12,
    fontSize: 13,
    color: colors.text,
  },
  sendBtn: {
    width: 46,
    height: 46,
    borderRadius: 14,
    backgroundColor: colors.primary,
    alignItems: 'center',
    justifyContent: 'center',
  },
  examplesBox: {
    width: '100%',
    gap: 8,
    marginTop: 10,
  },
  examplesHeader: {
    fontSize: 12,
    fontWeight: '700',
    color: colors.textMuted,
    paddingHorizontal: 4,
  },
  exampleCard: {
    width: '100%',
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 10,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    borderRadius: 16,
    padding: 13,
  },
  exampleText: {
    flex: 1,
    fontSize: 13,
    color: colors.text,
    lineHeight: 20,
  },
});
