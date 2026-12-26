import { Platform } from 'react-native';
import * as Speech from 'expo-speech';
import { createAudioPlayer } from 'expo-audio';
import { File, Paths } from 'expo-file-system';

type WebAudioLike = {
  src: string;
  play: () => Promise<void>;
  pause: () => void;
  currentTime: number;
};

let sharedWebAudio: WebAudioLike | null = null;

function ensureWebAudio(): WebAudioLike | null {
  if (Platform.OS !== 'web' || typeof window === 'undefined' || !('Audio' in window)) return null;
  if (!sharedWebAudio) {
    const AudioCtor = (window as unknown as { Audio: new () => WebAudioLike }).Audio;
    sharedWebAudio = new AudioCtor();
  }
  return sharedWebAudio;
}

export function unlockWebAudio() {
  const audio = ensureWebAudio();
  if (!audio) return;
  try {
    audio.src = 'data:audio/wav;base64,UklGRigAAABXQVZFZm10IBIAAAABAAEARKwAAIhYAQACABAAAABkYXRhAgAAAAEA';
    void audio.play().catch(() => {});
  } catch {
    // ignore
  }
}

export function stopIraqiSpeech() {
  try { Speech.stop(); } catch { /* ignore */ }
  try {
    if (sharedWebAudio) {
      sharedWebAudio.pause();
      sharedWebAudio.currentTime = 0;
    }
  } catch { /* ignore */ }
}

export type SpeakOutcome = 'server-iraqi' | 'autoplay-blocked' | 'device-tts';

/**
 * Plays Sayarty's server-synthesized Baghdadi Iraqi voice (audio/wav from Gemini or audio/mpeg from Azure).
 */
export async function speakIraqiReply(
  iraqiText: string,
  serverAudioBase64?: string | null,
  serverAudioMimeType?: string | null
): Promise<SpeakOutcome> {
  if (!iraqiText?.trim()) return 'device-tts';
  stopIraqiSpeech();

  if (serverAudioBase64) {
    const mime = serverAudioMimeType || 'audio/wav';
    if (Platform.OS === 'web') {
      const audio = ensureWebAudio();
      if (audio) {
        try {
          audio.src = `data:${mime};base64,${serverAudioBase64}`;
          await audio.play();
          return 'server-iraqi';
        } catch {
          return 'autoplay-blocked';
        }
      }
    } else {
      try {
        const ext = mime.includes('mpeg') ? 'mp3' : 'wav';
        const file = new File(Paths.cache, `sayarty-reply-${Date.now()}.${ext}`);
        const bytes = Uint8Array.from(atob(serverAudioBase64), (c) => c.charCodeAt(0));
        await file.write(bytes);
        const player = createAudioPlayer(file.uri);
        player.play();
        return 'server-iraqi';
      } catch {
        // fall through on native only
      }
    }
  }

  Speech.speak(iraqiText, { language: 'ar-IQ', rate: 0.96, pitch: 1.0 });
  return 'device-tts';
}
