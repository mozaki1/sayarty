import { useState } from 'react';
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

/**
 * Reusable React Native hook for real microphone recording on iOS & Android.
 * Records compressed m4a/mp4 audio and encodes it to Base64 for our closed server API.
 */
export function useVoiceRecorder() {
  const recorder = useAudioRecorder(RecordingPresets.HIGH_QUALITY);
  const [isRecording, setIsRecording] = useState(false);

  async function startRecording(): Promise<boolean> {
    const permission = await requestRecordingPermissionsAsync();
    if (!permission.granted) {
      return false;
    }

    await setAudioModeAsync({
      allowsRecording: true,
      playsInSilentMode: true,
    });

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
