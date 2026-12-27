import React, { useEffect, useState } from 'react';
import {
  Alert,
  Image,
  Linking,
  Modal,
  Platform,
  Pressable,
  ScrollView,
  Share,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { resolveMediaUrl, resolveThumbUrl, sayartyApi } from '../api/sayartyApi';
import { colors } from '../theme/colors';
import { AppLang, RankedCarDto } from '../types/sayarty';

interface Props {
  lang: AppLang;
  car: RankedCarDto;
  sessionId?: string | null;
  onBack: () => void;
}

const ANGLE_LABELS_AR = ['أمامي', 'خلفي', 'المقصورة', 'المقاعد والبانوراما'];
const ANGLE_LABELS_EN = ['Front', 'Rear', 'Cockpit', 'Rear Cabin'];

export function CarDetailScreen({ lang, car, sessionId, onBack }: Props) {
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);
  const resolvedPhotos = (car.photoUrls ?? [])
    .map((u) => resolveMediaUrl(u))
    .filter((u): u is string => Boolean(u));
  const resolvedThumbs = (car.photoUrls ?? [])
    .map((u) => resolveThumbUrl(u))
    .filter((u): u is string => Boolean(u));
  const [activePhotoIdx, setActivePhotoIdx] = useState(0);
  const [lightboxOpen, setLightboxOpen] = useState(false);
  const [contactNote, setContactNote] = useState<string | null>(null);

  // Preload all 4 gallery photos immediately so flipping angles or opening full-screen zoom is 0ms instant!
  useEffect(() => {
    setActivePhotoIdx(0);
    resolvedPhotos.forEach((uri) => {
      if (uri.startsWith('http')) {
        void Image.prefetch(uri).catch(() => {});
      }
    });
  }, [car.id]);

  const totalPhotos = resolvedPhotos.length;
  const safeIdx = totalPhotos > 0 ? Math.min(activePhotoIdx, totalPhotos - 1) : 0;
  const heroPhoto = resolvedPhotos[safeIdx] ?? null;

  function goPrev() {
    if (totalPhotos <= 1) return;
    setActivePhotoIdx((idx) => (idx - 1 + totalPhotos) % totalPhotos);
  }

  function goNext() {
    if (totalPhotos <= 1) return;
    setActivePhotoIdx((idx) => (idx + 1) % totalPhotos);
  }

  function getAngleLabel(index: number) {
    return lang === 'ar'
      ? ANGLE_LABELS_AR[index] ?? `صورة ${index + 1}`
      : ANGLE_LABELS_EN[index] ?? `Photo ${index + 1}`;
  }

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
      const msg = `${t('رقم المعرض:', 'Showroom Phone:')} ${car.showroom.phoneNumber}`;
      setContactNote(msg);
      if (Platform.OS !== 'web') Alert.alert(t('رقم المعرض', 'Showroom Phone'), car.showroom.phoneNumber);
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

      {/* Interactive Showroom Car Photo Gallery + Hero Summary Card */}
      <View style={styles.heroCard}>
        {heroPhoto ? (
          <View style={styles.heroPhotoWrap}>
            <Pressable onPress={() => setLightboxOpen(true)} style={styles.heroTapArea}>
              <Image source={{ uri: heroPhoto }} style={styles.heroPhoto} resizeMode="cover" />
            </Pressable>

            {/* Photo counter + angle label pill */}
            <View style={styles.galleryCounterPill}>
              <Ionicons name="images-outline" size={12} color="#FFFFFF" />
              <Text style={styles.galleryCounterText}>
                {safeIdx + 1} / {totalPhotos} · {getAngleLabel(safeIdx)}
              </Text>
            </View>

            {/* Full-screen zoom button */}
            <Pressable onPress={() => setLightboxOpen(true)} style={styles.zoomBtn}>
              <Ionicons name="expand-outline" size={15} color="#FFFFFF" />
            </Pressable>

            {/* Previous / Next gallery arrows */}
            {totalPhotos > 1 && (
              <>
                <Pressable onPress={goPrev} style={[styles.arrowBtn, styles.arrowLeft]}>
                  <Ionicons name="chevron-back" size={20} color="#FFFFFF" />
                </Pressable>
                <Pressable onPress={goNext} style={[styles.arrowBtn, styles.arrowRight]}>
                  <Ionicons name="chevron-forward" size={20} color="#FFFFFF" />
                </Pressable>
              </>
            )}
          </View>
        ) : (
          <View style={styles.heroIcon}>
            <Ionicons name="car-sport" size={44} color={colors.primary} />
          </View>
        )}

        {/* Clickable Multi-Photo Gallery Thumbnail Strip */}
        {totalPhotos > 1 && (
          <ScrollView
            horizontal
            showsHorizontalScrollIndicator={false}
            style={styles.thumbScroll}
            contentContainerStyle={styles.thumbStrip}
          >
            {resolvedThumbs.map((uri, i) => (
              <Pressable
                key={i}
                onPress={() => setActivePhotoIdx(i)}
                style={[styles.miniThumbWrap, i === safeIdx && styles.miniThumbActive]}
              >
                <Image source={{ uri }} style={styles.miniThumb} resizeMode="cover" />
                <View style={styles.miniThumbCaption}>
                  <Text style={styles.miniThumbLabel} numberOfLines={1}>
                    {getAngleLabel(i)}
                  </Text>
                </View>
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

      {/* Full-Screen HD Gallery Lightbox Modal */}
      <Modal
        visible={lightboxOpen}
        transparent
        animationType="fade"
        onRequestClose={() => setLightboxOpen(false)}
      >
        <View style={styles.lightboxBackdrop}>
          <View style={styles.lightboxHeader}>
            <Text style={styles.lightboxTitle} numberOfLines={1}>
              {t(`${car.makeAr} ${car.modelAr} ${car.year}`, `${car.year} ${car.makeEn} ${car.modelEn}`)} · {safeIdx + 1}/{totalPhotos} ({getAngleLabel(safeIdx)})
            </Text>
            <Pressable onPress={() => setLightboxOpen(false)} style={styles.lightboxClose}>
              <Ionicons name="close" size={22} color="#FFFFFF" />
            </Pressable>
          </View>

          <View style={styles.lightboxStage}>
            {heroPhoto && (
              <Image source={{ uri: heroPhoto }} style={styles.lightboxImage} resizeMode="contain" />
            )}
            {totalPhotos > 1 && (
              <>
                <Pressable onPress={goPrev} style={[styles.lightboxArrow, styles.arrowLeft]}>
                  <Ionicons name="chevron-back" size={26} color="#FFFFFF" />
                </Pressable>
                <Pressable onPress={goNext} style={[styles.lightboxArrow, styles.arrowRight]}>
                  <Ionicons name="chevron-forward" size={26} color="#FFFFFF" />
                </Pressable>
              </>
            )}
          </View>

          {totalPhotos > 1 && (
            <ScrollView
              horizontal
              showsHorizontalScrollIndicator={false}
              style={styles.lightboxThumbBar}
              contentContainerStyle={styles.lightboxThumbStrip}
            >
              {resolvedThumbs.map((uri, i) => (
                <Pressable
                  key={i}
                  onPress={() => setActivePhotoIdx(i)}
                  style={[styles.lightboxThumb, i === safeIdx && styles.lightboxThumbActive]}
                >
                  <Image source={{ uri }} style={styles.miniThumb} resizeMode="cover" />
                </Pressable>
              ))}
            </ScrollView>
          )}
        </View>
      </Modal>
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
    padding: 14,
    alignItems: 'center',
    gap: 9,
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
    height: 215,
    borderRadius: 16,
    overflow: 'hidden',
    backgroundColor: '#0F172A',
    position: 'relative',
  },
  heroTapArea: {
    width: '100%',
    height: '100%',
  },
  heroPhoto: {
    width: '100%',
    height: '100%',
  },
  galleryCounterPill: {
    position: 'absolute',
    bottom: 10,
    left: 10,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 5,
    backgroundColor: 'rgba(15, 23, 42, 0.8)',
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 999,
  },
  galleryCounterText: {
    fontSize: 11,
    fontWeight: '700',
    color: '#FFFFFF',
  },
  zoomBtn: {
    position: 'absolute',
    top: 10,
    right: 10,
    width: 32,
    height: 32,
    borderRadius: 16,
    backgroundColor: 'rgba(15, 23, 42, 0.72)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  arrowBtn: {
    position: 'absolute',
    top: '50%',
    marginTop: -18,
    width: 34,
    height: 34,
    borderRadius: 17,
    backgroundColor: 'rgba(15, 23, 42, 0.62)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  arrowLeft: { left: 8 },
  arrowRight: { right: 8 },
  thumbScroll: {
    width: '100%',
    flexGrow: 0,
  },
  thumbStrip: {
    flexDirection: 'row',
    gap: 8,
    paddingVertical: 2,
  },
  miniThumbWrap: {
    width: 82,
    height: 58,
    borderRadius: 10,
    overflow: 'hidden',
    borderWidth: 2,
    borderColor: colors.border,
    position: 'relative',
  },
  miniThumbActive: {
    borderColor: colors.primary,
  },
  miniThumb: {
    width: '100%',
    height: '100%',
  },
  miniThumbCaption: {
    position: 'absolute',
    bottom: 0,
    left: 0,
    right: 0,
    backgroundColor: 'rgba(15, 23, 42, 0.65)',
    paddingHorizontal: 4,
    paddingVertical: 2,
  },
  miniThumbLabel: {
    fontSize: 9,
    fontWeight: '700',
    color: '#FFFFFF',
    textAlign: 'center',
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
  conditionNote: { fontSize: 13, color: colors.textMuted, textAlign: 'center', marginTop: 2 },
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
  lightboxBackdrop: {
    flex: 1,
    backgroundColor: 'rgba(5, 10, 18, 0.96)',
    justifyContent: 'space-between',
    paddingVertical: 20,
    paddingHorizontal: 14,
  },
  lightboxHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 10,
  },
  lightboxTitle: {
    flex: 1,
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '700',
  },
  lightboxClose: {
    width: 36,
    height: 36,
    borderRadius: 18,
    backgroundColor: 'rgba(255,255,255,0.16)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  lightboxStage: {
    flex: 1,
    justifyContent: 'center',
    alignItems: 'center',
    position: 'relative',
    marginVertical: 12,
  },
  lightboxImage: {
    width: '100%',
    height: '100%',
    maxWidth: 900,
  },
  lightboxArrow: {
    position: 'absolute',
    top: '50%',
    marginTop: -22,
    width: 44,
    height: 44,
    borderRadius: 22,
    backgroundColor: 'rgba(255,255,255,0.18)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  lightboxThumbBar: {
    flexGrow: 0,
  },
  lightboxThumbStrip: {
    flexDirection: 'row',
    gap: 10,
    justifyContent: 'center',
    paddingHorizontal: 6,
  },
  lightboxThumb: {
    width: 76,
    height: 54,
    borderRadius: 10,
    overflow: 'hidden',
    borderWidth: 2,
    borderColor: 'rgba(255,255,255,0.2)',
  },
  lightboxThumbActive: {
    borderColor: '#34D399',
  },
});
