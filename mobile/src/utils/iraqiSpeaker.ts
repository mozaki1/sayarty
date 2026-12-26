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

/**
 * Call synchronously inside a user tap (e.g. Mic press / Example tap) so Chrome unlocks
 * HTML5 Audio playback even after an async fetch + speech recognition completes.
 */
export function unlockWebAudio() {
  const audio = ensureWebAudio();
  if (!audio) return;
  try {
    // Tiny silent WAV pulse unlocks autoplay policy on Chrome/Safari cleanly
    audio.src = 'data:audio/wav;base64,UklGRigAAABXQVZFZm10IBIAAAABAAEARKwAAIhYAQACABAAAABkYXRhAgAAAAEA';
    void audio.play().catch(() => {});
  } catch {
    // ignore
  }
}

export function stopIraqiSpeech() {
  try {
    Speech.stop();
  } catch {
    // ignore
  }
  try {
    if (sharedWebAudio) {
      sharedWebAudio.pause();
      sharedWebAudio.currentTime = 0;
    }
  } catch {
    // ignore
  }
}

export type SpeakOutcome = 'azure-iraqi' | 'autoplay-blocked' | 'device-tts';

/**
 * Plays Sayarty's authentic Iraqi voice reply:
 * - When serverMp3Base64 is present (Azure ar-IQ-BasselNeural), ALWAYS plays the MP3
 *   and NEVER silently falls back to Chrome's formal Arabic voice!
 */
export async function speakIraqiReply(
  iraqiText: string,
  serverMp3Base64?: string | null
): Promise<SpeakOutcome> {
  if (!iraqiText?.trim()) return 'device-tts';
  stopIraqiSpeech();

  if (serverMp3Base64) {
    if (Platform.OS === 'web') {
      const audio = ensureWebAudio();
      if (audio) {
        try {
          audio.src = `data:audio/mpeg;base64,${serverMp3Base64}`;
          await audio.play();
          return 'azure-iraqi';
        } catch {
          // Do NOT fall back to robotic formal browser TTS — let user tap 🔊 Replay!
          return 'autoplay-blocked';
        }
      }
    } else {
      try {
        const file = new File(Paths.cache, `sayarty-reply-${Date.now()}.mp3`);
        const bytes = Uint8Array.from(atob(serverMp3Base64), (c) => c.charCodeAt(0));
        await file.write(bytes);
        const player = createAudioPlayer(file.uri);
        player.play();
        return 'azure-iraqi';
      } catch {
        // fall through on native only
      }
    }
  }

  Speech.speak(iraqiText, {
    language: 'ar-IQ',
    rate: 0.96,
    pitch: 1.0,
  });
  return 'device-tts';
}
