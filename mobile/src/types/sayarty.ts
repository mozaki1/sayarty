export type AppLang = 'ar' | 'en';

export interface ConversationTurn {
  id: string;
  role: 'user' | 'assistant';
  textAr: string;
  textEn?: string;
  audioBase64?: string | null;
  audioMimeType?: string | null;
  audioEngine?: string | null;
  matchCount?: number;
  isLiveDraft?: boolean;
}

export type ImportSpec = 0 | 1 | 2 | 3 | 4 | 5;
export type PaintStatus = 0 | 1 | 2 | 3 | 4;

export interface ShowroomInfo {
  id: string;
  nameAr: string;
  nameEn: string;
  governorateAr: string;
  governorateEn: string;
  districtAr: string;
  districtEn: string;
  phoneNumber: string;
  isVerified: boolean;
  trustScore: number;
}

export interface RankedCarDto {
  id: string;
  makeAr: string;
  makeEn: string;
  modelAr: string;
  modelEn: string;
  trim?: string | null;
  year: number;
  colorAr: string;
  colorEn: string;
  priceUsd: number;
  priceIraqiAr: string;
  priceIraqiEn: string;
  isNegotiable: boolean;
  acceptsTradeIn: boolean;
  specAr: string;
  specEn: string;
  plateAr: string;
  plateEn: string;
  mileageKm: number;
  engineAr: string;
  engineEn: string;
  paintAr: string;
  paintEn: string;
  conditionSummaryAr: string;
  conditionSummaryEn: string;
  cleanlinessScore: number;
  estimatedFairPriceUsd: number;
  dealBadgeKey: 'loqta' | 'fair' | 'above';
  dealBadgeAr: string;
  dealBadgeEn: string;
  sayartyScore: number;
  showroom: ShowroomInfo;
  photoUrls?: string[] | null;
}

export interface VoiceSearchRequest {
  transcriptText?: string | null;
  audioBase64?: string | null;
  audioMimeType?: string | null;
  sessionId?: string | null;
  lang: AppLang;
  deferTts?: boolean;
}

export interface VoiceSpeakResponse {
  audioBase64?: string | null;
  mimeType?: string | null;
  engine?: string | null;
}

export interface VoiceSearchResponse {
  sessionId: string;
  transcriptAr: string;
  spokenReplyAr: string;
  spokenReplyEn: string;
  spokenAudioBase64?: string | null;
  spokenAudioMimeType?: string | null;
  spokenAudioEngine?: string | null;
  understoodChipsAr: string[];
  understoodChipsEn: string[];
  exactMatch: boolean;
  relaxedReasonAr?: string | null;
  relaxedReasonEn?: string | null;
  cars: RankedCarDto[];
  shouldAutoListen?: boolean;
}

export interface VoiceListingDraftRequest {
  transcriptText?: string | null;
  audioBase64?: string | null;
  audioMimeType?: string | null;
  showroomNameAr?: string | null;
  dealerPhone?: string | null;
  photoDataUrls?: string[] | null;
}

export interface VoiceListingDraftResponse {
  draftId: string;
  transcriptAr: string;
  makeKey: string;
  makeAr: string;
  makeEn: string;
  modelKey: string;
  modelAr: string;
  modelEn: string;
  year: number;
  colorKey: string;
  colorAr: string;
  colorEn: string;
  priceUsd: number;
  priceIraqiAr: string;
  priceIraqiEn: string;
  importSpec: ImportSpec;
  plateCityKey: string;
  plateAr: string;
  mileageKm: number;
  paintStatus: PaintStatus;
  isNegotiable: boolean;
  acceptsTradeIn: boolean;
  previewCleanlinessScore: number;
  estimatedFairPriceUsd: number;
  previewDealBadgeAr: string;
  missingFieldsAr: string[];
}

export interface PublishListingRequest {
  draftId?: string | null;
  makeKey: string;
  modelKey: string;
  year: number;
  colorKey: string;
  priceUsd: number;
  importSpec: ImportSpec;
  plateCityKey: string;
  mileageKm: number;
  paintStatus: PaintStatus;
  isNegotiable: boolean;
  acceptsTradeIn: boolean;
  chassisClean: boolean;
  airbagsIntact: boolean;
  floodFree: boolean;
  showroomNameAr?: string | null;
  dealerPhone?: string | null;
  photoDataUrls?: string[] | null;
}
