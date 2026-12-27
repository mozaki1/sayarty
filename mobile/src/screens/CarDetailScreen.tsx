import React, { useState } from 'react';
import {
  Alert,
  Image,
  Linking,
  Platform,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { resolveMediaUrl, sayartyApi } from '../api/sayartyApi';
import { colors } from '../theme/colors';
import { AppLang, RankedCarDto } from '../types/sayarty';

interface Props {
  lang: AppLang;
  car: RankedCarDto;
  sessionId?: string | null;
  onBack: () => void;
}

export function CarDetailScreen({ lang, car, sessionId, onBack }: Props) {
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);
  const resolvedPhotos = (car.photoUrls ?? [])
    .map((u) => resolveMediaUrl(u))
    .filter((u): u is string => Boolean(u));
  const [activePhotoIdx, setActivePhotoIdx] = useState(0);
  const [contactNote, setContactNote] = useState<string | null>(null);
  const heroPhoto = resolvedPhotos[activePhotoIdx] ?? resolvedPhotos[0] ?? null;

  async function handleCall() {
    try {
      await sayartyApi.trackContactEvent(car.id, 'call', sessionId);
    } catch {
      // non-blocking analytics
    }
    const tel = `tel:${car.showroom.phoneNumber}`;
    if (await Linking.canOpenURL(tel)) {
      await Linking.openURL(tel);
    } else {
      Alert.alert(t('رقم المعرض', 'Showroom Phone'), car.showroom.phoneNumber);
    }
  }

  async function handleChat() {
    try {
      await sayartyApi.trackContactEvent(car.id, 'chat', sessionId);
    } catch {
      // non-blocking analytics
    }
    const msg = t(
      `تم فتح المحادثة مع ${car.showroom.nameAr} (${car.showroom.phoneNumber}) بخصوص ${car.makeAr} ${car.modelAr} ${car.year}.`,
      `Started in-app chat with ${car.showroom.nameEn} (${car.showroom.phoneNumber}) about the ${car.year} ${car.makeEn} ${car.modelEn}.`
    );
    setContactNote(msg);
    if (Platform.OS !== 'web') {
      Alert.alert(t('محادثة داخل سيارتي', 'Sayarty In-App Chat'), msg);
    }
  }

  async function handleShare() {
    try {
      await sayartyApi.trackContactEvent(car.id, 'share', sessionId);
    } catch {
      // non-blocking
    }
    await Share.share({
      message: `${car.makeAr} ${car.modelAr} ${car.year} — $${car.priceUsd.toLocaleString()} (${car.priceIraqiAr}) على تطبيق سيارتي (Sayarty)`,
    });
  }

  const specs = [
    [t('الوارد', 'Import Spec'), t(car.specAr, car.specEn)],
    [t('رقم اللوحة', 'Plate'), t(car.plateAr, car.plateEn)],
    [t('المسافة المقطوعة', 'Mileage'), `${car.mileageKm.toLocaleString()} ${t('كم', 'km')}`],
    [t('التفاوض', 'Negotiation'), car.isNegotiable ? t('أكو بيها مجال', 'Negotiable') : t('سعر قفل', 'Fixed')],
    [t('المحرك', 'Engine'), t(car.engineAr, car.engineEn)],
    [t('اللون', 'Color'), t(car.colorAr, car.colorEn)],
  ];

  return (
    <ScrollView contentContainerStyle={styles.container}>
      <View style={styles.topRow}>
        <Pressable onPress={onBack} style={styles.backBtn}>
          <Ionicons name={lang === 'ar' ? 'arrow-forward' : 'arrow-back'} size={16} color={colors.text} />
          <Text style={styles.backText}>{t('الرجوع للنتائج', 'Back to Results')}</Text>
        </Pressable>
        <Pressable onPress={handleShare} style={styles.shareBtn}>
          <Ionicons name="share-social-outline" size={18} color={colors.text} />
        </Pressable>
      </View>

      {/* Hero Photo & Summary Card */}
      <View style={styles.heroCard}>
        {heroPhoto ? (
          <View style={styles.heroPhotoWrap}>
            <Image source={{ uri: heroPhoto }} style={styles.heroPhoto} resizeMode="cover" />
          </View>
        ) : (
          <View style={styles.heroIcon}>
            <Ionicons name="car-sport" size={44} color={colors.primary} />
          </View>
        )}
        {resolvedPhotos.length > 1 && (
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.thumbStrip}>
            {resolvedPhotos.map((uri, i) => (
              <Pressable
                key={i}
                onPress={() => setActivePhotoIdx(i)}
                style={[styles.miniThumbWrap, i === activePhotoIdx && styles.miniThumbActive]}
              >
                <Image source={{ uri }} style={styles.miniThumb} resizeMode="cover" />
              </Pressable>
            ))}
          </ScrollView>
        )}
        <Text style={styles.heroTitle}>
          {t(`${car.makeAr} ${car.modelAr}`, `${car.makeEn} ${car.modelEn}`)} {car.year}
        </Text>
        <View style={styles.priceLine}>
          <Text style={styles.heroPrice}>${car.priceUsd.toLocaleString()}</Text>
          <Text style={styles.heroIraqi}>({t(car.priceIraqiAr, car.priceIraqiEn)})</Text>
        </View>
        <View style={styles.badgesRow}>
          <View style={[styles.badge, car.dealBadgeKey === 'loqta' ? styles.loqtaBg : styles.primaryBg]}>
            <Text
              style={[
                styles.badgeText,
                { color: car.dealBadgeKey === 'loqta' ? colors.loqta : colors.primary },
              ]}
            >
              {t(car.dealBadgeAr, car.dealBadgeEn)}
            </Text>
          </View>
          <View style={[styles.badge, styles.successBg]}>
            <Text style={[styles.badgeText, { color: colors.success }]}>
              {t(`مقياس النظافة ${car.cleanlinessScore}/100`, `Cleanliness ${car.cleanlinessScore}/100`)}
            </Text>
          </View>
        </View>
        <Text style={styles.conditionNote}>{t(car.conditionSummaryAr, car.conditionSummaryEn)}</Text>
      </View>

      {/* Specs Grid */}
      <View style={styles.grid}>
        {specs.map(([label, val], idx) => (
          <View key={idx} style={styles.specBox}>
            <Text style={styles.specLabel}>{label}</Text>
            <Text style={styles.specValue}>{val}</Text>
          </View>
        ))}
      </View>

      {/* Showroom Card */}
      <View style={styles.showroomCard}>
        <View style={{ flex: 1 }}>
          <Text style={styles.showroomName}>{t(car.showroom.nameAr, car.showroom.nameEn)}</Text>
          <Text style={styles.verifiedText}>
            {car.showroom.isVerified
              ? t('✓ معرض موثّق على سيارتي', '✓ Verified on Sayarty')
              : t('معرض مسجّل', 'Registered Seller')}
          </Text>
        </View>
        <Text style={styles.fairHint}>
          {t(`تقييم السوق: $${car.estimatedFairPriceUsd.toLocaleString()}`, `Market Est: $${car.estimatedFairPriceUsd.toLocaleString()}`)}
        </Text>
      </View>

      {/* Action Buttons (Keeps users inside Sayarty) */}
      {contactNote && (
        <View style={styles.contactToast}>
          <Text style={styles.contactToastText}>{contactNote}</Text>
        </View>
      )}
      <View style={styles.actionsRow}>
        <Pressable onPress={handleCall} style={styles.callBtn}>
          <Ionicons name="call" size={18} color={colors.primaryText} />
          <Text style={styles.callBtnText}>{t('اتصال بالمعرض', 'Call Dealer')}</Text>
        </Pressable>
        <Pressable onPress={handleChat} style={styles.chatBtn}>
          <Ionicons name="chatbubble-ellipses-outline" size={18} color={colors.text} />
          <Text style={styles.chatBtnText}>{t('محادثة داخل سيارتي', 'Sayarty Chat')}</Text>
        </Pressable>
      </View>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: { padding: 16, gap: 14, paddingBottom: 30 },
  topRow: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  backBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 12,
    paddingVertical: 8,
    borderRadius: 12,
  },
  backText: { fontSize: 13, fontWeight: '700', color: colors.text },
  shareBtn: {
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 9,
    borderRadius: 12,
  },
  heroCard: {
    backgroundColor: colors.card,
    borderRadius: 20,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 18,
    alignItems: 'center',
    gap: 8,
  },
  heroIcon: {
    width: 82,
    height: 68,
    borderRadius: 18,
    backgroundColor: colors.surfaceAlt,
    alignItems: 'center',
    justifyContent: 'center',
  },
  heroPhotoWrap: {
    width: '100%',
    height: 205,
    borderRadius: 16,
    overflow: 'hidden',
    backgroundColor: colors.surfaceAlt,
  },
  heroPhoto: {
    width: '100%',
    height: '100%',
  },
  thumbStrip: {
    flexDirection: 'row',
    gap: 8,
    paddingVertical: 2,
  },
  miniThumbWrap: {
    width: 56,
    height: 42,
    borderRadius: 8,
    overflow: 'hidden',
    borderWidth: 2,
    borderColor: 'transparent',
  },
  miniThumbActive: {
    borderColor: colors.primary,
  },
  miniThumb: {
    width: '100%',
    height: '100%',
  },
  contactToast: {
    backgroundColor: colors.primaryLight,
    borderWidth: 1,
    borderColor: '#9CD5BE',
    borderRadius: 12,
    padding: 10,
  },
  contactToastText: {
    fontSize: 12,
    fontWeight: '700',
    color: colors.primary,
    textAlign: 'center',
  },
  heroTitle: { fontSize: 19, fontWeight: '800', color: colors.text, textAlign: 'center' },
  priceLine: { flexDirection: 'row', alignItems: 'baseline', gap: 6 },
  heroPrice: { fontSize: 22, fontWeight: '800', color: colors.primary },
  heroIraqi: { fontSize: 13, fontWeight: '600', color: colors.textMuted },
  badgesRow: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'center', gap: 8 },
  badge: { paddingHorizontal: 11, paddingVertical: 5, borderRadius: 999 },
  loqtaBg: { backgroundColor: colors.loqtaBg },
  primaryBg: { backgroundColor: colors.primaryLight },
  successBg: { backgroundColor: colors.successBg },
  badgeText: { fontSize: 12, fontWeight: '700' },
  conditionNote: { fontSize: 13, color: colors.textMuted, textAlign: 'center', marginTop: 4 },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: 10 },
  specBox: {
    width: '48%',
    backgroundColor: colors.card,
    borderRadius: 14,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 12,
    gap: 4,
  },
  specLabel: { fontSize: 12, color: colors.textMuted },
  specValue: { fontSize: 13, fontWeight: '700', color: colors.text },
  showroomCard: {
    backgroundColor: colors.card,
    borderRadius: 16,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 14,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  showroomName: { fontSize: 14, fontWeight: '700', color: colors.text },
  verifiedText: { fontSize: 12, fontWeight: '700', color: colors.success, marginTop: 3 },
  fairHint: { fontSize: 12, fontWeight: '600', color: colors.textMuted },
  actionsRow: { flexDirection: 'row', gap: 10, marginTop: 4 },
  callBtn: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    backgroundColor: colors.primary,
    paddingVertical: 14,
    borderRadius: 16,
  },
  callBtnText: { fontSize: 14, fontWeight: '800', color: colors.primaryText },
  chatBtn: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    paddingVertical: 14,
    borderRadius: 16,
  },
  chatBtnText: { fontSize: 14, fontWeight: '700', color: colors.text },
});
