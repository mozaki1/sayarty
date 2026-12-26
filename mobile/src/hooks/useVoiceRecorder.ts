import { useState } from 'react';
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

async function blobUriToBase64(uri: string): Promise<{ base64: string; mimeType: string }> {
  const res = await fetch(uri);
  const blob = await res.blob();
  const mimeType = blob.type || 'audio/webm';
  const base64 = await new Promise<string>((resolve, reject) => {
    const reader = new FileReader();
    reader.onloadend = () => {
      const result = typeof reader.result === 'string' ? reader.result : '';
      const comma = result.indexOf(',');
      resolve(comma >= 0 ? result.slice(comma + 1) : result);
    };
    reader.onerror = () => reject(new Error('Failed to read recorded web audio.'));
    reader.readAsDataURL(blob);
  });
  return { base64, mimeType };
}

/**
 * Reusable React Native hook for real microphone recording on iOS, Android & Web.
 * Encodes audio to Base64 for our closed .NET server API (zero AI keys on device!).
 */
export function useVoiceRecorder() {
  const recorder = useAudioRecorder(RecordingPresets.HIGH_QUALITY);
  const [isRecording, setIsRecording] = useState(false);

  async function startRecording(): Promise<boolean> {
    const permission = await requestRecordingPermissionsAsync();
    if (!permission.granted) {
      return false;
    }

    if (Platform.OS !== 'web') {
      await setAudioModeAsync({
        allowsRecording: true,
        playsInSilentMode: true,
      });
    }

    await recorder.prepareToRecordAsync();
    recorder.record();
    setIsRecording(true);
    return true;
  }

  async function stopAndEncodeBase64(): Promise<RecordedAudioPayload | null> {
    try {
      await recorder.stop();
    } finally {
      setIsRecording(false);
    }

    const uri = recorder.uri;
    if (!uri) return null;

    if (Platform.OS === 'web') {
      return await blobUriToBase64(uri);
    }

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
