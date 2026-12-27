import React from 'react';
import {
  ActivityIndicator,
  FlatList,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  View,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors } from '../theme/colors';
import { AppLang, RankedCarDto, VoiceSearchResponse } from '../types/sayarty';
import { SpeakOutcome } from '../utils/iraqiSpeaker';

interface Props {
  lang: AppLang;
  loading: boolean;
  searchResult: VoiceSearchResponse | null;
  allCars: RankedCarDto[];
  voiceEngineBadge: SpeakOutcome | null;
  onSelectCar: (car: RankedCarDto) => void;
  onRefine: (followUpAr: string) => Promise<void>;
  onResetAll: () => void;
  onBackToMic: () => void;
  onReplayReply: () => void;
}

export function ResultsScreen({
  lang,
  loading,
  searchResult,
  allCars,
  voiceEngineBadge,
  onSelectCar,
  onRefine,
  onResetAll,
  onBackToMic,
  onReplayReply,
}: Props) {
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);
  const cars = searchResult ? searchResult.cars : allCars;
  const chips = searchResult
    ? lang === 'ar'
      ? searchResult.understoodChipsAr
      : searchResult.understoodChipsEn
    : [t('كل السيارات المتوفرة', 'All Available Cars')];

  return (
    <View style={styles.root}>
      {/* Sayarty Iraqi Reply, Transcript Heard & Understood Filter Chips */}
      <View style={styles.summaryCard}>
        {searchResult?.transcriptAr ? (
          <View style={styles.heardRow}>
            <Ionicons name="mic-outline" size={14} color={colors.primary} />
            <Text style={[styles.heardText, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
              {t(`سمعتك: «${searchResult.transcriptAr}»`, `Heard: "${searchResult.transcriptAr}"`)}
            </Text>
          </View>
        ) : null}
        <View style={styles.summaryHeader}>
          <Text style={[styles.replyText, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
            {searchResult
              ? t(searchResult.spokenReplyAr, searchResult.spokenReplyEn)
              : t(`أكو ${cars.length} سيارة مفحوصة ومقيّمة حالياً.`, `Showing ${cars.length} ranked Iraqi cars.`)}
          </Text>
          {searchResult && (
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
              <Pressable onPress={onReplayReply} style={styles.speakerBtn}>
                <Ionicons name="volume-high" size={16} color={colors.primary} />
                <Text style={styles.tapPlayText}>
                  {voiceEngineBadge === 'autoplay-blocked'
                    ? t('اضغط للسماع', 'Tap to hear')
                    : t('إعادة', 'Replay')}
                </Text>
              </Pressable>
              <Pressable onPress={onResetAll}>
                <Text style={styles.resetLink}>{t('الكل', 'All')}</Text>
              </Pressable>
            </View>
          )}
        </View>
        {searchResult && voiceEngineBadge && (
          <Text style={styles.voiceSourceLabel}>
            {voiceEngineBadge === 'server-iraqi'
              ? t(
                  `🔊 صوت بغدادي ذكي (${searchResult.spokenAudioEngine ?? 'Gemini Iraqi'})`,
                  `🔊 Iraqi AI Voice (${searchResult.spokenAudioEngine ?? 'Gemini Iraqi'})`
                )
              : voiceEngineBadge === 'autoplay-blocked'
                ? t('🔊 اضغط أيقونة السماعة لسماع الرد بصوت عراقي', '🔊 Tap the speaker icon to hear the Iraqi voice reply')
                : t('🔊 صوت المتصفح الافتراضي', '🔊 Browser Default TTS')}
          </Text>
        )}

        <View style={styles.chipWrap}>
          {chips.map((ch, idx) => (
            <View key={idx} style={styles.chip}>
              <Text style={styles.chipText}>{ch}</Text>
            </View>
          ))}
        </View>
      </View>

      {/* One-Tap Iraqi Voice Follow-Up Bar */}
      <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.refineRow}>
        <Pressable onPress={onBackToMic} style={styles.refinePrimary}>
          <Ionicons name="mic" size={14} color={colors.primaryText} />
          <Text style={styles.refinePrimaryText}>{t('اسأل سيارتي', 'Ask Sayarty')}</Text>
        </Pressable>
        <Pressable onPress={() => onRefine('ماكو أرخص شوية؟')} style={styles.refineChip}>
          <Text style={styles.refineChipText}>{t('«ماكو أرخص شوية؟»', '"Any cheaper?"')}</Text>
        </Pressable>
        <Pressable onPress={() => onRefine('أكو بيها مجال؟')} style={styles.refineChip}>
          <Text style={styles.refineChipText}>{t('«أكو بيها مجال؟»', '"Negotiable?"')}</Text>
        </Pressable>
        <Pressable onPress={() => onRefine('بس لون أبيض')} style={styles.refineChip}>
          <Text style={styles.refineChipText}>{t('«بس أبيض»', '"White only"')}</Text>
        </Pressable>
      </ScrollView>

      {loading ? (
        <View style={styles.centerBox}>
          <ActivityIndicator size="large" color={colors.primary} />
        </View>
      ) : (
        <FlatList
          data={cars}
          keyExtractor={(item) => item.id}
          contentContainerStyle={styles.listContent}
          renderItem={({ item }) => (
            <Pressable onPress={() => onSelectCar(item)} style={styles.carCard}>
              <View style={styles.carMainRow}>
                <View style={styles.carIconBox}>
                  <Ionicons name="car-sport-outline" size={32} color={colors.primary} />
                  <Text style={styles.yearText}>{item.year}</Text>
                </View>

                <View style={styles.carInfo}>
                  <View style={styles.titlePriceRow}>
                    <Text style={styles.carTitle} numberOfLines={1}>
                      {t(`${item.makeAr} ${item.modelAr}`, `${item.makeEn} ${item.modelEn}`)}
                    </Text>
                    <Text style={styles.priceUsd}>${item.priceUsd.toLocaleString()}</Text>
                  </View>

                  <View style={styles.subPriceRow}>
                    <Text style={styles.priceIraqi}>{t(item.priceIraqiAr, item.priceIraqiEn)}</Text>
                    <View
                      style={[
                        styles.dealBadge,
                        item.dealBadgeKey === 'loqta' ? styles.dealLoqta : styles.dealFair,
                      ]}
                    >
                      <Text
                        style={[
                          styles.dealBadgeText,
                          { color: item.dealBadgeKey === 'loqta' ? colors.loqta : colors.primary },
                        ]}
                      >
                        {t(item.dealBadgeAr, item.dealBadgeEn)}
                      </Text>
                    </View>
                  </View>

                  <View style={styles.tagsRow}>
                    <View style={styles.tagGreen}>
                      <Text style={styles.tagGreenText}>{t(item.paintAr, item.paintEn)}</Text>
                    </View>
                    <View style={styles.tagNeutral}>
                      <Text style={styles.tagNeutralText}>{t(item.plateAr, item.plateEn)}</Text>
                    </View>
                    {item.isNegotiable && (
                      <View style={styles.tagNeutral}>
                        <Text style={styles.tagNeutralText}>{t('بيها مجال', 'Negotiable')}</Text>
                      </View>
                    )}
                  </View>
                </View>
              </View>

              <View style={styles.carFooter}>
                <Text style={styles.showroomText} numberOfLines={1}>
                  {t(item.showroom.nameAr, item.showroom.nameEn)}
                </Text>
                <Text style={styles.cleanScoreText}>
                  {t(`نظافة ${item.cleanlinessScore}/100`, `Clean ${item.cleanlinessScore}/100`)}
                </Text>
              </View>
            </Pressable>
          )}
        />
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  summaryCard: {
    marginHorizontal: 16,
    marginTop: 12,
    padding: 14,
    borderRadius: 18,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    gap: 10,
  },
  summaryHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: 10,
  },
  heardRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    backgroundColor: colors.surfaceAlt,
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 10,
  },
  heardText: {
    flex: 1,
    fontSize: 12,
    fontWeight: '600',
    color: colors.textMuted,
  },
  replyText: {
    flex: 1,
    fontSize: 13,
    fontWeight: '700',
    color: colors.text,
    lineHeight: 20,
  },
  resetLink: {
    fontSize: 13,
    fontWeight: '700',
    color: colors.primary,
  },
  speakerBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 5,
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 8,
    paddingVertical: 6,
    borderRadius: 999,
  },
  tapPlayText: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.primary,
  },
  voiceSourceLabel: {
    fontSize: 11,
    fontWeight: '600',
    color: colors.primary,
  },
  chipWrap: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
  },
  chip: {
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 999,
  },
  chipText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.primary,
  },
  refineRow: {
    paddingHorizontal: 16,
    paddingVertical: 10,
    gap: 8,
    alignItems: 'center',
  },
  refinePrimary: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    backgroundColor: colors.primary,
    paddingHorizontal: 12,
    paddingVertical: 7,
    borderRadius: 999,
  },
  refinePrimaryText: {
    fontSize: 12,
    fontWeight: '700',
    color: colors.primaryText,
  },
  refineChip: {
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 12,
    paddingVertical: 7,
    borderRadius: 999,
  },
  refineChipText: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.text,
  },
  centerBox: { flex: 1, justifyContent: 'center', alignItems: 'center' },
  listContent: { paddingHorizontal: 16, paddingBottom: 24, gap: 12 },
  carCard: {
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    overflow: 'hidden',
  },
  carMainRow: {
    flexDirection: 'row',
    padding: 13,
    gap: 12,
    alignItems: 'center',
  },
  carIconBox: {
    width: 72,
    height: 72,
    borderRadius: 16,
    backgroundColor: colors.surfaceAlt,
    alignItems: 'center',
    justifyContent: 'center',
  },
  yearText: {
    fontSize: 12,
    fontWeight: '700',
    color: colors.textMuted,
    marginTop: 2,
  },
  carInfo: { flex: 1, gap: 5 },
  titlePriceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 8,
  },
  carTitle: {
    flex: 1,
    fontSize: 15,
    fontWeight: '800',
    color: colors.text,
  },
  priceUsd: {
    fontSize: 15,
    fontWeight: '800',
    color: colors.primary,
  },
  subPriceRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    gap: 6,
  },
  priceIraqi: {
    fontSize: 12,
    fontWeight: '600',
    color: colors.textMuted,
  },
  dealBadge: {
    paddingHorizontal: 8,
    paddingVertical: 2,
    borderRadius: 999,
  },
  dealLoqta: { backgroundColor: colors.loqtaBg },
  dealFair: { backgroundColor: colors.primaryLight },
  dealBadgeText: { fontSize: 12, fontWeight: '700' },
  tagsRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 6, marginTop: 2 },
  tagGreen: {
    backgroundColor: colors.successBg,
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 8,
  },
  tagGreenText: { fontSize: 12, fontWeight: '600', color: colors.success },
  tagNeutral: {
    backgroundColor: colors.surfaceAlt,
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 8,
  },
  tagNeutralText: { fontSize: 12, color: colors.text },
  carFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    backgroundColor: colors.surfaceAlt,
    paddingHorizontal: 13,
    paddingVertical: 8,
    borderTopWidth: 1,
    borderTopColor: colors.border,
  },
  showroomText: { flex: 1, fontSize: 12, color: colors.textMuted },
  cleanScoreText: { fontSize: 12, fontWeight: '700', color: colors.text },
});
