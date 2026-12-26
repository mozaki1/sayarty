import { Platform } from 'react-native';
import * as Speech from 'expo-speech';
import { createAudioPlayer } from 'expo-audio';
import { File, Paths } from 'expo-file-system';

let activeWebAudio: { pause: () => void } | null = null;

export function stopIraqiSpeech() {
  try {
    Speech.stop();
  } catch {
    // ignore
  }
  try {
    activeWebAudio?.pause();
    activeWebAudio = null;
  } catch {
    // ignore
  }
}

/**
 * Speaks Sayarty's Iraqi reply out loud:
 * 1. If the closed server returned Azure Iraqi Neural MP3 audio (ar-IQ-BasselNeural), plays that authentic Baghdadi voice!
 * 2. Otherwise falls back cleanly to device/browser Arabic TTS (preferring ar-IQ voice when installed).
 */
export async function speakIraqiReply(iraqiText: string, serverMp3Base64?: string | null): Promise<void> {
  if (!iraqiText?.trim()) return;
  stopIraqiSpeech();

  // Tier 1: Authentic server-side Azure Iraqi Neural Voice MP3 (ar-IQ-BasselNeural / ar-IQ-RanaNeural)
  if (serverMp3Base64) {
    try {
      if (Platform.OS === 'web' && typeof window !== 'undefined' && 'Audio' in window) {
        const AudioCtor = (window as unknown as { Audio: new (src: string) => { play: () => Promise<void>; pause: () => void } }).Audio;
        const audio = new AudioCtor(`data:audio/mpeg;base64,${serverMp3Base64}`);
        activeWebAudio = audio;
        await audio.play();
        return;
      }

      const file = new File(Paths.cache, `sayarty-reply-${Date.now()}.mp3`);
      const bytes = Uint8Array.from(atob(serverMp3Base64), (c) => c.charCodeAt(0));
      await file.write(bytes);
      const player = createAudioPlayer(file.uri);
      player.play();
      return;
    } catch {
      // Fall through cleanly to expo-speech
    }
  }

  // Tier 2: Instant zero-key device/browser speech synthesis (prefers ar-IQ -> any ar-* voice)
  let chosenVoice: string | undefined;
  let chosenLang = 'ar-IQ';

  try {
    const voices = await Speech.getAvailableVoicesAsync();
    const iraqVoice = voices.find((v) => v.language?.toLowerCase().startsWith('ar-iq'));
    const anyArabic = voices.find((v) => v.language?.toLowerCase().startsWith('ar'));
    const best = iraqVoice ?? anyArabic;
    if (best) {
      chosenVoice = best.identifier;
      chosenLang = best.language || 'ar-IQ';
    }
  } catch {
    // default to ar-IQ
  }

  Speech.speak(iraqiText, {
    language: chosenLang,
    voice: chosenVoice,
    rate: 0.96,
    pitch: 1.0,
  });
}
