import { useEffect, useRef, useState } from 'react';
import { Platform } from 'react-native';
import {
  RecordingPresets,
  requestRecordingPermissionsAsync,
  setAudioModeAsync,
  useAudioRecorder,
} from 'expo-audio';
import { File } from 'expo-file-system';

export interface RecordedAudioPayload {
  base64: string;
  mimeType: string;
}

export interface StartRecordingOptions {
  /** Automatically stop recording after user speaks and pauses (Web Audio VAD). */
  autoStopOnSilence?: boolean;
  /** Milliseconds of silence after speech before auto-stopping (default 1500ms). */
  silenceMs?: number;
  /** Maximum milliseconds to wait if user never starts speaking before auto-cancelling (default 7000ms). */
  maxNoSpeechMs?: number;
  /** Called once speech sound is first detected above ambient noise. */
  onSpeechDetected?: () => void;
  /** Called automatically when VAD stops recording (null if user stayed silent / cancelled). */
  onAutoStop?: (audio: RecordedAudioPayload | null) => void;
}

function blobToBase64(blob: Blob): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onloadend = () => {
      const result = typeof reader.result === 'string' ? reader.result : '';
      const comma = result.indexOf(',');
      resolve(comma >= 0 ? result.slice(comma + 1) : result);
    };
    reader.onerror = () => reject(new Error('Failed to read recorded audio.'));
    reader.readAsDataURL(blob);
  });
}

/**
 * Reusable microphone hook with Web Audio Voice Activity Detection (VAD):
 * - On Web (Chrome/Edge): uses MediaRecorder (audio/webm) + optional silence auto-stop so you can talk hands-free!
 * - On iOS & Android: uses expo-audio + expo-file-system (audio/mp4).
 */
export function useVoiceRecorder() {
  const nativeRecorder = useAudioRecorder(RecordingPresets.HIGH_QUALITY);
  const [isRecording, setIsRecording] = useState(false);

  const webRecorderRef = useRef<MediaRecorder | null>(null);
  const webChunksRef = useRef<Blob[]>([]);
  const webStreamRef = useRef<MediaStream | null>(null);
  const vadTimerRef = useRef<ReturnType<typeof setInterval> | null>(null);
  const vadCtxRef = useRef<AudioContext | null>(null);
  const stoppingRef = useRef(false);

  function cleanupVad() {
    if (vadTimerRef.current) {
      clearInterval(vadTimerRef.current);
      vadTimerRef.current = null;
    }
    if (vadCtxRef.current) {
      try { void vadCtxRef.current.close(); } catch { /* ignore */ }
      vadCtxRef.current = null;
    }
  }

  useEffect(() => {
    return () => {
      cleanupVad();
      try { webRecorderRef.current?.stop(); } catch { /* ignore */ }
      webStreamRef.current?.getTracks().forEach((tr) => tr.stop());
    };
  }, []);

  async function stopAndEncodeBase64(): Promise<RecordedAudioPayload | null> {
    cleanupVad();

    if (Platform.OS === 'web') {
      const rec = webRecorderRef.current;
      if (!rec || stoppingRef.current) {
        setIsRecording(false);
        return null;
      }
      stoppingRef.current = true;

      const blob = await new Promise<Blob>((resolve) => {
        rec.onstop = () => {
          const out = new Blob(webChunksRef.current, { type: rec.mimeType || 'audio/webm' });
          webStreamRef.current?.getTracks().forEach((tr) => tr.stop());
          webStreamRef.current = null;
          webRecorderRef.current = null;
          stoppingRef.current = false;
          resolve(out);
        };
        try {
          if (rec.state !== 'inactive') {
            rec.stop();
          } else {
            webStreamRef.current?.getTracks().forEach((tr) => tr.stop());
            webStreamRef.current = null;
            webRecorderRef.current = null;
            stoppingRef.current = false;
            resolve(new Blob(webChunksRef.current, { type: rec.mimeType || 'audio/webm' }));
          }
        } catch {
          stoppingRef.current = false;
          resolve(new Blob([]));
        }
      });

      setIsRecording(false);
      if (blob.size === 0) return null;
      const base64 = await blobToBase64(blob);
      const cleanMime = (blob.type || 'audio/webm').split(';')[0];
      return { base64, mimeType: cleanMime };
    }

    try {
      await nativeRecorder.stop();
    } finally {
      setIsRecording(false);
    }

    const uri = nativeRecorder.uri;
    if (!uri) return null;

    const file = new File(uri);
    const base64 = await file.base64();
    const mimeType = uri.endsWith('.wav')
      ? 'audio/wav'
      : uri.endsWith('.3gp')
        ? 'audio/3gpp'
        : 'audio/mp4';

    return { base64, mimeType };
  }

  function cancelRecording() {
    cleanupVad();
    if (Platform.OS === 'web') {
      const rec = webRecorderRef.current;
      webRecorderRef.current = null;
      webChunksRef.current = [];
      try {
        if (rec && rec.state !== 'inactive') {
          rec.onstop = null;
          rec.stop();
        }
      } catch { /* ignore */ }
      webStreamRef.current?.getTracks().forEach((tr) => tr.stop());
      webStreamRef.current = null;
      stoppingRef.current = false;
      setIsRecording(false);
      return;
    }
    void nativeRecorder.stop().finally(() => setIsRecording(false));
  }

  async function startRecording(options?: StartRecordingOptions): Promise<boolean> {
    if (Platform.OS === 'web') {
      if (typeof navigator === 'undefined' || !navigator.mediaDevices?.getUserMedia) {
        return false;
      }
      cancelRecording();

      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      webStreamRef.current = stream;
      webChunksRef.current = [];
      const mime = MediaRecorder.isTypeSupported('audio/webm;codecs=opus')
        ? 'audio/webm;codecs=opus'
        : 'audio/webm';
      const rec = new MediaRecorder(stream, { mimeType: mime });
      rec.ondataavailable = (ev) => {
        if (ev.data && ev.data.size > 0) webChunksRef.current.push(ev.data);
      };
      webRecorderRef.current = rec;
      rec.start(250);
      setIsRecording(true);

      // Voice Activity Detection (hands-free silence auto-stop!)
      if (options?.autoStopOnSilence && typeof window !== 'undefined') {
        try {
          const AudioCtx =
            window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
          const ctx = new AudioCtx();
          vadCtxRef.current = ctx;
          const src = ctx.createMediaStreamSource(stream);
          const analyser = ctx.createAnalyser();
          analyser.fftSize = 512;
          src.connect(analyser);

          const data = new Float32Array(analyser.fftSize);
          const silenceTargetMs = options.silenceMs ?? 1500;
          const maxNoSpeechMs = options.maxNoSpeechMs ?? 7000;
          const startTime = Date.now();
          let heardSpeech = false;
          let speechFrames = 0;
          let lastLoudAt = Date.now();

          vadTimerRef.current = setInterval(() => {
            if (!webRecorderRef.current || stoppingRef.current) {
              cleanupVad();
              return;
            }
            analyser.getFloatTimeDomainData(data);
            let sumSq = 0;
            for (let i = 0; i < data.length; i++) {
              sumSq += data[i] * data[i];
            }
            const rms = Math.sqrt(sumSq / data.length);
            const now = Date.now();

            if (rms > 0.022) {
              speechFrames += 1;
              lastLoudAt = now;
              if (!heardSpeech && speechFrames >= 2) {
                heardSpeech = true;
                options.onSpeechDetected?.();
              }
            } else if (heardSpeech && now - lastLoudAt >= silenceTargetMs) {
              // User finished speaking and paused cleanly -> auto-stop & send to Gemini!
              cleanupVad();
              void stopAndEncodeBase64().then((audio) => {
                options.onAutoStop?.(audio);
              });
            } else if (!heardSpeech && now - startTime >= maxNoSpeechMs) {
              // User stayed silent -> gracefully turn off mic without sending empty audio
              cancelRecording();
              options.onAutoStop?.(null);
            }
          }, 100);
        } catch {
          // If VAD setup fails, manual Stop button still works cleanly
        }
      }

      return true;
    }

    const permission = await requestRecordingPermissionsAsync();
    if (!permission.granted) return false;

    await setAudioModeAsync({
      allowsRecording: true,
      playsInSilentMode: true,
    });

    await nativeRecorder.prepareToRecordAsync();
    nativeRecorder.record();
    setIsRecording(true);
    return true;
  }

  return {
    isRecording,
    startRecording,
    stopAndEncodeBase64,
    cancelRecording,
  };
}
