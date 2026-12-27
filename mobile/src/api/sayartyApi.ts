import { Platform } from 'react-native';
import {
  PublishListingRequest,
  RankedCarDto,
  VoiceListingDraftRequest,
  VoiceListingDraftResponse,
  VoiceSearchRequest,
  VoiceSearchResponse,
  VoiceSpeakResponse,
} from '../types/sayarty';

/**
 * Thin-client API module for Sayarty (سيارتي).
 * Zero AI keys, zero Iraqi ontology, and zero ranking logic live inside the mobile app!
 * Set EXPO_PUBLIC_API_URL in .env (e.g. your Azure Container Apps HTTPS URL for Abu Zainab).
 */
const DEFAULT_API_URL = 'http://localhost:5281';
const PRIVATE_LAN_HTTP_REGEX = /^http:\/\/(192\.168\.|10\.|172\.(1[6-9]|2\d|3[0-1])\.)/i;

export function getApiBaseUrl(): string {
  const configured = process.env.EXPO_PUBLIC_API_URL?.trim();
  const resolved = (configured && configured.length > 0 ? configured : DEFAULT_API_URL).replace(/\/+$/, '');

  // When previewing on local Chrome (http://localhost:8081), never break if laptop Wi-Fi DHCP IP changes!
  if (
    Platform.OS === 'web' &&
    typeof window !== 'undefined' &&
    (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') &&
    PRIVATE_LAN_HTTP_REGEX.test(resolved)
  ) {
    return DEFAULT_API_URL;
  }

  return resolved;
}

export function resolveMediaUrl(url?: string | null): string | null {
  if (!url) return null;
  const trimmed = url.trim();
  if (!trimmed) return null;
  if (/^(https?:|data:|file:|blob:)/i.test(trimmed)) return trimmed;
  return `${getApiBaseUrl()}${trimmed.startsWith('/') ? '' : '/'}${trimmed}`;
}

/**
 * Resolves ultra-fast ~12KB thumbnail URL for feed cards & thumbnail strips (/cars/thumbs/*.jpg).
 * Passes through uploaded data: URIs or external URLs unchanged.
 */
export function resolveThumbUrl(url?: string | null): string | null {
  if (!url) return null;
  const trimmed = url.trim();
  if (!trimmed) return null;
  if (trimmed.startsWith('/cars/') && !trimmed.startsWith('/cars/thumbs/')) {
    const fileName = trimmed.slice('/cars/'.length);
    return `${getApiBaseUrl()}/cars/thumbs/${fileName}`;
  }
  return resolveMediaUrl(trimmed);
}

async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const url = `${getApiBaseUrl()}${path}`;
  const response = await fetch(url, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      Accept: 'application/json',
      ...(init?.headers ?? {}),
    },
  });

  if (!response.ok) {
    let detail = `HTTP ${response.status}`;
    try {
      const problem = await response.json();
      detail = problem.detail || problem.title || detail;
    } catch {
      // ignore non-JSON body
    }
    throw new Error(detail);
  }

  return (await response.json()) as T;
}

export const sayartyApi = {
  checkHealth: () =>
    requestJson<{ service: string; status: string; voiceAudioAiConfigured: boolean }>('/health'),

  voiceSearch: (payload: VoiceSearchRequest) =>
    requestJson<VoiceSearchResponse>('/api/v1/voice/search', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  voiceRefine: (payload: VoiceSearchRequest) =>
    requestJson<VoiceSearchResponse>('/api/v1/voice/refine', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  speakIraqi: (textAr: string) =>
    requestJson<VoiceSpeakResponse>('/api/v1/voice/speak', {
      method: 'POST',
      body: JSON.stringify({ textAr }),
    }),

  createVoiceListingDraft: (payload: VoiceListingDraftRequest) =>
    requestJson<VoiceListingDraftResponse>('/api/v1/voice/listing-draft', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  getAllListings: () => requestJson<RankedCarDto[]>('/api/v1/listings'),

  getListingById: (id: string) => requestJson<RankedCarDto>(`/api/v1/listings/${encodeURIComponent(id)}`),

  publishListing: (payload: PublishListingRequest) =>
    requestJson<RankedCarDto>('/api/v1/listings', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  trackContactEvent: (listingId: string, channel: 'call' | 'chat' | 'share', sessionId?: string | null) =>
    requestJson<{ tracked: boolean }>(`/api/v1/listings/${encodeURIComponent(listingId)}/contact-event`, {
      method: 'POST',
      body: JSON.stringify({ channel, sessionId }),
    }),
};
