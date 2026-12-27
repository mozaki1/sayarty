import { Platform } from 'react-native';
import * as Speech from 'expo-speech';
import { createAudioPlayer, setAudioModeAsync } from 'expo-audio';
import { File, Paths } from 'expo-file-system';

interface AudioContextLike {
  state: string;
  resume: () => Promise<void>;
  createBuffer: (channels: number, length: number, sampleRate: number) => unknown;
  createBufferSource: () => {
    buffer: unknown;
    connect: (dest: unknown) => void;
    start: (when?: number) => void;
    stop: () => void;
    onended: (() => void) | null;
  };
  decodeAudioData: (audioData: ArrayBuffer) => Promise<unknown>;
  destination: unknown;
}

interface WebAudioElementLike {
  src: string;
  play: () => Promise<void>;
  pause: () => void;
  currentTime: number;
  onended: (() => void) | null;
}

let webAudioCtx: AudioContextLike | null = null;
let activeWebSource: { stop: () => void; onended: (() => void) | null } | null = null;
let activeFallbackAudio: WebAudioElementLike | null = null;
let activeBlobUrl: string | null = null;
let playbackGeneration = 0;

function getWebAudioContext(): AudioContextLike | null {
  if (Platform.OS !== 'web' || typeof window === 'undefined') return null;
  if (!webAudioCtx) {
    const win = window as unknown as {
      AudioContext?: new () => AudioContextLike;
      webkitAudioContext?: new () => AudioContextLike;
    };
    const Ctor = win.AudioContext || win.webkitAudioContext;
    if (Ctor) {
      webAudioCtx = new Ctor();
    }
  }
  return webAudioCtx;
}

function base64ToUint8Array(base64: string): Uint8Array {
  const binary = atob(base64);
  const len = binary.length;
  const bytes = new Uint8Array(len);
  for (let i = 0; i < len; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes;
}

/**
 * Must be invoked synchronously inside a user tap/click handler on Web!
 * Permanently unlocks Chrome/Safari Web Audio API for the tab session,
 * so async Gemini TTS replies play automatically with zero autoplay block.
 */
export function unlockWebAudio() {
  const ctx = getWebAudioContext();
  if (!ctx) return;
  try {
    if (ctx.state === 'suspended') {
      void ctx.resume().catch(() => {});
    }
    const silent = ctx.createBuffer(1, 1, 22050);
    const src = ctx.createBufferSource();
    src.buffer = silent;
    src.connect(ctx.destination);
    src.start(0);
  } catch {
    // ignore unlock errors
  }
}

export function stopIraqiSpeech() {
  playbackGeneration += 1;
  try { Speech.stop(); } catch { /* ignore */ }
  try {
    if (activeWebSource) {
      activeWebSource.onended = null;
      activeWebSource.stop();
      activeWebSource = null;
    }
  } catch {
    activeWebSource = null;
  }
  try {
    if (activeFallbackAudio) {
      activeFallbackAudio.onended = null;
      activeFallbackAudio.pause();
      activeFallbackAudio.currentTime = 0;
      activeFallbackAudio = null;
    }
  } catch {
    activeFallbackAudio = null;
  }
  if (activeBlobUrl && typeof URL !== 'undefined' && typeof URL.revokeObjectURL === 'function') {
    try { URL.revokeObjectURL(activeBlobUrl); } catch { /* ignore */ }
    activeBlobUrl = null;
  }
}

export type SpeakOutcome = 'server-iraqi' | 'autoplay-blocked' | 'device-tts';

/**
 * Plays Sayarty's server-synthesized Baghdadi Iraqi voice (audio/wav from Gemini or audio/mpeg from Azure).
 * Calls `onFinished` ONLY when playback completes naturally (not when manually stopped) so hands-free auto-listen can open cleanly!
 */
export async function speakIraqiReply(
  iraqiText: string,
  serverAudioBase64?: string | null,
  serverAudioMimeType?: string | null,
  onFinished?: () => void
): Promise<SpeakOutcome> {
  if (!iraqiText?.trim()) return 'device-tts';
  stopIraqiSpeech();
  const myGen = playbackGeneration;
  const notifyDone = () => {
    if (myGen === playbackGeneration) {
      onFinished?.();
    }
  };

  if (serverAudioBase64) {
    const mime = serverAudioMimeType || 'audio/wav';
    if (Platform.OS === 'web') {
      const bytes = base64ToUint8Array(serverAudioBase64);

      // Primary Web path: Web Audio API (permanently unlocked by unlockWebAudio, handles large WAV cleanly!)
      const ctx = getWebAudioContext();
      if (ctx) {
        try {
          if (ctx.state === 'suspended') {
            await ctx.resume();
          }
          if (ctx.state === 'running') {
            const copy = new ArrayBuffer(bytes.byteLength);
            new Uint8Array(copy).set(bytes);
            const audioBuffer = await ctx.decodeAudioData(copy);
            if (myGen !== playbackGeneration) return 'server-iraqi';
            const source = ctx.createBufferSource();
            source.buffer = audioBuffer;
            source.connect(ctx.destination);
            source.onended = () => {
              if (activeWebSource === source) activeWebSource = null;
              notifyDone();
            };
            activeWebSource = source;
            source.start(0);
            return 'server-iraqi';
          }
        } catch {
          // fall through to Blob ObjectURL HTMLAudioElement fallback
        }
      }

      // Secondary Web path: Blob + ObjectURL
      try {
        const blob = new Blob([bytes.buffer as ArrayBuffer], { type: mime });
        const url = URL.createObjectURL(blob);
        activeBlobUrl = url;
        const AudioCtor = (window as unknown as { Audio: new (src?: string) => WebAudioElementLike }).Audio;
        const el = new AudioCtor(url);
        el.onended = () => {
          if (activeFallbackAudio === el) activeFallbackAudio = null;
          notifyDone();
        };
        activeFallbackAudio = el;
        await el.play();
        return 'server-iraqi';
      } catch {
        return 'autoplay-blocked';
      }
    } else {
      // Native iOS & Android: switch back from recording mode to loud speaker mode first!
      try {
        await setAudioModeAsync({
          allowsRecording: false,
          playsInSilentMode: true,
        });
        const ext = mime.includes('mpeg') ? 'mp3' : 'wav';
        const file = new File(Paths.cache, `sayarty-reply-${Date.now()}.${ext}`);
        const bytes = base64ToUint8Array(serverAudioBase64);
        await file.write(bytes);
        const player = createAudioPlayer(file.uri);
        player.play();
        return 'server-iraqi';
      } catch {
        // fall through on native only
      }
    }
  }

  Speech.speak(iraqiText, {
    language: 'ar-IQ',
    rate: 0.96,
    pitch: 1.0,
    onDone: notifyDone,
  });
  return 'device-tts';
}
