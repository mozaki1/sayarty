import { useRef, useState } from 'react';
import { Platform } from 'react-native';

interface BrowserSpeechRecognition {
  lang: string;
  interimResults: boolean;
  maxAlternatives: number;
  continuous: boolean;
  onresult: ((event: { results: ArrayLike<ArrayLike<{ transcript: string }>> }) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
}

type SpeechCtor = new () => BrowserSpeechRecognition;

function getWebSpeechCtor(): SpeechCtor | null {
  if (Platform.OS !== 'web' || typeof window === 'undefined') return null;
  const w = window as unknown as {
    SpeechRecognition?: SpeechCtor;
    webkitSpeechRecognition?: SpeechCtor;
  };
  return w.SpeechRecognition ?? w.webkitSpeechRecognition ?? null;
}

/**
 * Browser Iraqi Arabic (ar-IQ) speech recognizer on Chrome/Edge:
 * 1) Fallback mode when GEMINI_API_KEY is not configured.
 * 2) Best-effort live real-time captions while MediaRecorder records audio for Gemini!
 */
export function useBrowserIraqiSpeech() {
  const [isWebListening, setIsWebListening] = useState(false);
  const recognitionRef = useRef<BrowserSpeechRecognition | null>(null);
  const captionRef = useRef<BrowserSpeechRecognition | null>(null);
  const supported = getWebSpeechCtor() !== null;

  function startWebSpeech(
    langCode: 'ar-IQ' | 'en-US',
    onTranscript: (text: string) => void,
    onError: (message: string) => void,
    onInterim?: (partial: string) => void
  ) {
    const Ctor = getWebSpeechCtor();
    if (!Ctor) {
      onError('Browser speech recognition is only supported in Chrome / Edge.');
      return;
    }

    const rec = new Ctor();
    rec.lang = langCode;
    rec.interimResults = true;
    rec.maxAlternatives = 1;
    rec.continuous = false;

    let finalText = '';
    rec.onresult = (event) => {
      const chunks: string[] = [];
      for (let i = 0; i < event.results.length; i++) {
        const piece = event.results[i]?.[0]?.transcript?.trim();
        if (piece) chunks.push(piece);
      }
      const combined = chunks.join(' ').trim();
      finalText = combined;
      if (combined) onInterim?.(combined);
    };

    rec.onerror = (event) => {
      setIsWebListening(false);
      onError(`Mic error: ${event.error}`);
    };

    rec.onend = () => {
      setIsWebListening(false);
      if (finalText) {
        onTranscript(finalText);
      }
    };

    recognitionRef.current = rec;
    setIsWebListening(true);
    rec.start();
  }

  function stopWebSpeech() {
    try { recognitionRef.current?.stop(); } catch { /* ignore */ }
    setIsWebListening(false);
  }

  /**
   * Non-blocking live Arabic caption stream while MediaRecorder captures high-accuracy audio for Gemini.
   * Uses ar-SA (broadly supported by Chrome) and STRICTLY filters out non-Arabic English-fallback gibberish!
   */
  function startLiveCaption(onPartial: (text: string) => void) {
    stopLiveCaption();
    const Ctor = getWebSpeechCtor();
    if (!Ctor) return;
    try {
      const rec = new Ctor();
      rec.lang = 'ar-SA';
      rec.interimResults = true;
      rec.maxAlternatives = 1;
      rec.continuous = true;
      rec.onresult = (event) => {
        const chunks: string[] = [];
        for (let i = 0; i < event.results.length; i++) {
          const piece = event.results[i]?.[0]?.transcript?.trim();
          if (piece) chunks.push(piece);
        }
        const combined = chunks.join(' ').trim();
        // Guard: NEVER show English fallback gibberish like "A colonel grows." — Arabic script only!
        if (combined && /[\u0600-\u06FF]/.test(combined)) {
          onPartial(combined);
        }
      };
      rec.onerror = () => {
        // Silently ignore — Gemini MediaRecorder remains the source of truth
      };
      captionRef.current = rec;
      rec.start();
    } catch {
      captionRef.current = null;
    }
  }

  function stopLiveCaption() {
    try { captionRef.current?.stop(); } catch { /* ignore */ }
    captionRef.current = null;
  }

  return {
    supported,
    isWebListening,
    startWebSpeech,
    stopWebSpeech,
    startLiveCaption,
    stopLiveCaption,
  };
}
