import React, { ComponentRef, useEffect, useRef, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { colors } from '../theme/colors';
import { AppLang, ConversationTurn } from '../types/sayarty';

interface Props {
  lang: AppLang;
  turns: ConversationTurn[];
  liveTranscript?: string | null;
  recordingSeconds?: number;
  isListening?: boolean;
  isAutoListening?: boolean;
  isProcessing?: boolean;
  compact?: boolean;
  onReplayTurn: (turn: ConversationTurn) => void;
  onClearConversation?: () => void;
}

export function ConversationThread({
  lang,
  turns,
  liveTranscript,
  recordingSeconds,
  isListening = false,
  isAutoListening = false,
  isProcessing = false,
  compact = false,
  onReplayTurn,
  onClearConversation,
}: Props) {
  const t = (ar: string, en: string) => (lang === 'ar' ? ar : en);
  const [collapsed, setCollapsed] = useState(false);
  const scrollRef = useRef<ComponentRef<typeof ScrollView> | null>(null);

  const hasLiveUserBubble = isListening || isProcessing;
  const visibleTurns = collapsed ? turns.slice(-2) : turns;
  const hiddenCount = turns.length - visibleTurns.length;

  function scrollToLatest() {
    requestAnimationFrame(() => {
      scrollRef.current?.scrollToEnd({ animated: false });
    });
  }

  useEffect(() => {
    scrollToLatest();
  }, [turns.length, collapsed, liveTranscript, isListening, isProcessing]);

  if (turns.length === 0 && !hasLiveUserBubble) {
    return null;
  }

  function renderBubble(turn: ConversationTurn) {
    const isUser = turn.role === 'user';
    return (
      <View
        key={turn.id}
        style={[styles.bubbleRow, isUser ? styles.bubbleRowUser : styles.bubbleRowAssistant]}
      >
        <View style={[styles.bubble, isUser ? styles.userBubble : styles.assistantBubble]}>
          <View style={styles.bubbleMeta}>
            <Text style={[styles.senderLabel, isUser ? styles.senderUser : styles.senderAssistant]}>
              {isUser ? t('أنت', 'You') : t('سيارتي', 'Sayarty')}
            </Text>
            {!isUser && typeof turn.matchCount === 'number' && (
              <Text style={styles.matchTag}>
                {turn.matchCount === 1
                  ? t('سيارة واحدة', '1 car')
                  : t(`${turn.matchCount} سيارات`, `${turn.matchCount} cars`)}
              </Text>
            )}
          </View>

          <Text
            style={[
              styles.bubbleText,
              isUser ? styles.userBubbleText : styles.assistantBubbleText,
              { textAlign: lang === 'ar' ? 'right' : 'left' },
            ]}
          >
            {isUser ? turn.textAr : lang === 'ar' ? turn.textAr : turn.textEn || turn.textAr}
          </Text>

          {!isUser && (
            <View style={styles.replyFooter}>
              <Pressable onPress={() => onReplayTurn(turn)} style={styles.replayBtn}>
                <Ionicons name="volume-high" size={14} color={colors.primary} />
                <Text style={styles.replayText}>{t('اسمع بالعراقي', 'Replay Iraqi')}</Text>
              </Pressable>
            </View>
          )}
        </View>
      </View>
    );
  }

  return (
    <View style={styles.wrapper}>
      <View style={styles.headerRow}>
        <View style={styles.titleGroup}>
          <Ionicons name="chatbubbles-outline" size={15} color={colors.primary} />
          <Text style={styles.headerTitle}>
            {t('محادثتك مع «سيارتي»', 'Your Conversation with Sayarty')}
          </Text>
          {turns.length > 0 && (
            <View style={styles.countPill}>
              <Text style={styles.countText}>{Math.ceil(turns.length / 2)}</Text>
            </View>
          )}
        </View>

        <View style={styles.headerActions}>
          {turns.length > 2 && (
            <Pressable onPress={() => setCollapsed((prev) => !prev)} style={styles.linkBtn}>
              <Text style={styles.linkText}>
                {collapsed
                  ? t(`عرض الكل (+${hiddenCount})`, `Show all (+${hiddenCount})`)
                  : t('الأحدث فقط', 'Latest only')}
              </Text>
            </Pressable>
          )}
          {onClearConversation && turns.length > 0 && (
            <Pressable
              onPress={() => {
                setCollapsed(false);
                onClearConversation();
              }}
              style={styles.linkBtn}
            >
              <Text style={styles.clearText}>{t('جديدة', 'New')}</Text>
            </Pressable>
          )}
        </View>
      </View>

      {/* Full conversation thread (auto-scrolled to newest bubble!) */}
      {visibleTurns.length > 0 && (
        <ScrollView
          ref={scrollRef}
          style={[styles.scrollArea, compact ? styles.scrollCompact : styles.scrollExpanded]}
          contentContainerStyle={styles.messagesList}
          onContentSizeChange={scrollToLatest}
          nestedScrollEnabled
        >
          {visibleTurns.map(renderBubble)}
        </ScrollView>
      )}

      {/* Live speaking / hands-free listening / processing bubble pinned cleanly right below latest reply */}
      {hasLiveUserBubble && (
        <View style={[styles.bubbleRow, styles.bubbleRowUser]}>
          <View style={[styles.bubble, styles.liveBubble]}>
            <View style={styles.bubbleMeta}>
              <View style={styles.liveDot} />
              <Text style={styles.liveSender}>
                {isListening
                  ? isAutoListening
                    ? t(
                        `دورك تحچي الآن (بدون ضغط زر)... 0:${String(recordingSeconds ?? 0).padStart(2, '0')}`,
                        `Your turn (hands-free)... 0:${String(recordingSeconds ?? 0).padStart(2, '0')}`
                      )
                    : t(
                        `أنت تتكلم الآن... 0:${String(recordingSeconds ?? 0).padStart(2, '0')}`,
                        `Listening... 0:${String(recordingSeconds ?? 0).padStart(2, '0')}`
                      )
                  : t('جاري فهم كلامك والرد بالعراقي...', 'Understanding & replying in Iraqi...')}
              </Text>
            </View>
            <Text style={[styles.bubbleText, styles.userBubbleText, { textAlign: lang === 'ar' ? 'right' : 'left' }]}>
              {liveTranscript?.trim()
                ? `«${liveTranscript.trim()}»`
                : isListening
                  ? isAutoListening
                    ? t('احچي جوابك بالعراقي — يرسل تلقائياً من تسكت', 'Speak your reply in Iraqi — auto-sends when you pause')
                    : t('احچي بالعراقي... يرسل تلقائياً من تسكت أو اضغط إيقاف', 'Speak in Iraqi — auto-sends on pause or tap Stop')
                  : t('جاري تفريغ صوتك بالعراقي بـ Gemini...', 'Transcribing your Iraqi voice with Gemini...')}
            </Text>
          </View>
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  wrapper: {
    width: '100%',
    backgroundColor: colors.card,
    borderRadius: 18,
    borderWidth: 1,
    borderColor: colors.border,
    padding: 12,
    gap: 8,
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  titleGroup: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
  },
  headerTitle: {
    fontSize: 12,
    fontWeight: '800',
    color: colors.text,
  },
  countPill: {
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 7,
    paddingVertical: 1,
    borderRadius: 999,
  },
  countText: {
    fontSize: 11,
    fontWeight: '800',
    color: colors.primary,
  },
  headerActions: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  linkBtn: {
    paddingVertical: 2,
    paddingHorizontal: 4,
  },
  linkText: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.primary,
  },
  clearText: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.textMuted,
  },
  scrollArea: {
    width: '100%',
  },
  scrollCompact: {
    maxHeight: 240,
  },
  scrollExpanded: {
    maxHeight: 300,
  },
  messagesList: {
    gap: 8,
    paddingVertical: 2,
  },
  bubbleRow: {
    width: '100%',
    flexDirection: 'row',
  },
  bubbleRowUser: {
    justifyContent: 'flex-end',
  },
  bubbleRowAssistant: {
    justifyContent: 'flex-start',
  },
  bubble: {
    maxWidth: '92%',
    borderRadius: 14,
    paddingHorizontal: 11,
    paddingVertical: 8,
    gap: 4,
  },
  userBubble: {
    backgroundColor: colors.primaryLight,
    borderWidth: 1,
    borderColor: '#B7DFCE',
  },
  assistantBubble: {
    backgroundColor: colors.surfaceAlt,
    borderWidth: 1,
    borderColor: colors.border,
  },
  liveBubble: {
    backgroundColor: '#FEF2F2',
    borderWidth: 1,
    borderColor: '#FCA5A5',
  },
  bubbleMeta: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 6,
  },
  senderLabel: {
    fontSize: 11,
    fontWeight: '800',
  },
  senderUser: {
    color: colors.primary,
  },
  senderAssistant: {
    color: colors.textMuted,
  },
  liveDot: {
    width: 7,
    height: 7,
    borderRadius: 4,
    backgroundColor: colors.danger,
  },
  liveSender: {
    fontSize: 11,
    fontWeight: '800',
    color: colors.danger,
  },
  matchTag: {
    fontSize: 10,
    fontWeight: '700',
    color: colors.primary,
    backgroundColor: colors.primaryLight,
    paddingHorizontal: 6,
    paddingVertical: 1,
    borderRadius: 999,
  },
  bubbleText: {
    fontSize: 13,
    lineHeight: 19,
  },
  userBubbleText: {
    fontWeight: '700',
    color: colors.text,
  },
  assistantBubbleText: {
    fontWeight: '600',
    color: colors.text,
  },
  replyFooter: {
    flexDirection: 'row',
    justifyContent: 'flex-end',
    marginTop: 2,
  },
  replayBtn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    backgroundColor: colors.card,
    borderWidth: 1,
    borderColor: colors.border,
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 999,
  },
  replayText: {
    fontSize: 11,
    fontWeight: '700',
    color: colors.primary,
  },
});
