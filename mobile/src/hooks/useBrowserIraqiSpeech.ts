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
 * Instant zero-key Iraqi Arabic (ar-IQ) live microphone recognizer for Chrome/Edge web testing
 * whenever the server's GEMINI_API_KEY is not yet configured.
 */
export function useBrowserIraqiSpeech() {
  const [isWebListening, setIsWebListening] = useState(false);
  const recognitionRef = useRef<BrowserSpeechRecognition | null>(null);
  const supported = getWebSpeechCtor() !== null;

  function startWebSpeech(
    langCode: 'ar-IQ' | 'en-US',
    onTranscript: (text: string) => void,
    onError: (message: string) => void
  ) {
    const Ctor = getWebSpeechCtor();
    if (!Ctor) {
      onError('Browser speech recognition is only supported in Chrome / Edge.');
      return;
    }

    const rec = new Ctor();
    rec.lang = langCode;
    rec.interimResults = false;
    rec.maxAlternatives = 1;
    rec.continuous = false;

    rec.onresult = (event) => {
      const transcript = event.results?.[0]?.[0]?.transcript?.trim() ?? '';
      setIsWebListening(false);
      if (transcript) {
        onTranscript(transcript);
      } else {
        onError('لم يتم سماع صوت واضح — جرّب مرة ثانية.');
      }
    };

    rec.onerror = (event) => {
      setIsWebListening(false);
      onError(`Mic error: ${event.error}`);
    };

    rec.onend = () => {
      setIsWebListening(false);
    };

    recognitionRef.current = rec;
    setIsWebListening(true);
    rec.start();
  }

  function stopWebSpeech() {
    recognitionRef.current?.stop();
    setIsWebListening(false);
  }

  return {
    supported,
    isWebListening,
    startWebSpeech,
    stopWebSpeech,
  };
}
