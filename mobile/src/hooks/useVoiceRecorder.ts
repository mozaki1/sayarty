import { useRef, useState } from 'react';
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
 * Reusable microphone hook:
 * - On Web (Chrome/Edge): uses native MediaRecorder (audio/webm) directly for crystal-clear Iraqi audio sent to Gemini!
 * - On iOS & Android: uses expo-audio + expo-file-system (audio/mp4).
 */
export function useVoiceRecorder() {
  const nativeRecorder = useAudioRecorder(RecordingPresets.HIGH_QUALITY);
  const [isRecording, setIsRecording] = useState(false);

  const webRecorderRef = useRef<MediaRecorder | null>(null);
  const webChunksRef = useRef<Blob[]>([]);
  const webStreamRef = useRef<MediaStream | null>(null);

  async function startRecording(): Promise<boolean> {
    if (Platform.OS === 'web') {
      if (typeof navigator === 'undefined' || !navigator.mediaDevices?.getUserMedia) {
        return false;
      }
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

  async function stopAndEncodeBase64(): Promise<RecordedAudioPayload | null> {
    if (Platform.OS === 'web') {
      const rec = webRecorderRef.current;
      if (!rec) {
        setIsRecording(false);
        return null;
      }

      const blob = await new Promise<Blob>((resolve) => {
        rec.onstop = () => {
          const out = new Blob(webChunksRef.current, { type: rec.mimeType || 'audio/webm' });
          webStreamRef.current?.getTracks().forEach((tr) => tr.stop());
          webStreamRef.current = null;
          webRecorderRef.current = null;
          resolve(out);
        };
        rec.stop();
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

  return {
    isRecording,
    startRecording,
    stopAndEncodeBase64,
  };
}
