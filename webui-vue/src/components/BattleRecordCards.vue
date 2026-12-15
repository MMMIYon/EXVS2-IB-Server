<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BattleHistoryPlayer, BattleHistorySummary } from '@/api/records'
import SnowPager from './SnowPager.vue'

const props = withDefaults(
  defineProps<{
    summaries: BattleHistorySummary[]
    mode?: string | null
    day?: string | null
  }>(),
  {
    summaries: () => [],
    mode: null,
    day: null,
  },
)

const { t } = useI18n()

const PAGE_SIZE = 20
const page = ref(1)

watch(
  () => props.summaries,
  () => {
    page.value = 1
  },
)

const pageCount = computed(() => Math.max(1, Math.ceil(props.summaries.length / PAGE_SIZE)))
const pageItems = computed(() => props.summaries.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

function detailUrl(battleHistoryId: number): string {
  const params = new URLSearchParams()
  if (props.mode) params.set('mode', props.mode)
  if (props.day) params.set('day', props.day)
  const q = params.toString()
  return q ? `/Records/Battle/${battleHistoryId}?${q}` : `/Records/Battle/${battleHistoryId}`
}

function formatTime(playedAt: number): string {
  if (!playedAt) return ''
  const d = new Date(playedAt * 1000)
  return `${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}`
}

function modeLabel(mode: string): string {
  if (!mode) return ''
  const lower = mode.toLowerCase()
  if (lower.endsWith('solo')) return t('battle_records_solo')
  if (lower.endsWith('team')) return t('battle_records_team')
  return t('results_mode_triad')
}

function ourPlayers(item: BattleHistorySummary): BattleHistoryPlayer[] {
  const list: BattleHistoryPlayer[] = []
  if (item.selfPlayer) list.push(item.selfPlayer)
  if (item.teammate) list.push(item.teammate)
  return list
}

function playerName(p: BattleHistoryPlayer): string {
  return p.hasCard ? p.playerName : t('s_foreign_player')
}

function streakCount(item: BattleHistorySummary): number {
  return (item.selfPlayer?.consecutiveWinCount ?? 0) + (item.isWin ? 1 : 0)
}
</script>

<template>
  <div class="snow-battle-list">
    <RouterLink v-for="item in pageItems" :key="item.battleHistoryId" class="snow-battle" :to="detailUrl(item.battleHistoryId)">
      <span class="snow-battle-arrow"></span>
      <div class="snow-battle-head">
        <span class="snow-battle-time">{{ formatTime(item.playedAt) }}</span>
        <span class="snow-battle-mode">{{ modeLabel(item.battleMode) }}</span>
        <span v-if="item.isWin && streakCount(item) > 1" class="snow-battle-streak">
          {{ streakCount(item) }} WINS
        </span>
      </div>

      <div class="snow-battle-body">
        <div class="snow-battle-side">
          <span class="snow-battle-result" :class="item.isWin ? 'win' : 'lose'">
            {{ item.isWin ? 'WIN' : 'LOSE' }}
          </span>
          <div class="snow-battle-team">
            <div v-for="(player, idx) in ourPlayers(item)" :key="`our-${idx}`" class="snow-battle-ms">
              <img class="snow-battle-ms-img" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" alt="" />
              <p class="snow-battle-ms-name">{{ playerName(player) }}</p>
            </div>
          </div>
        </div>

        <div class="snow-battle-vs">
          <span class="vs-img" aria-label="VS"></span>
        </div>

        <div class="snow-battle-side">
          <div class="snow-battle-team">
            <div v-for="(player, idx) in item.opponents || []" :key="`enemy-${idx}`" class="snow-battle-ms">
              <img class="snow-battle-ms-img flip-x" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" alt="" />
              <p class="snow-battle-ms-name">{{ playerName(player) }}</p>
            </div>
          </div>
          <span class="snow-battle-result" :class="item.isWin ? 'lose' : 'win'">
            {{ item.isWin ? 'LOSE' : 'WIN' }}
          </span>
        </div>
      </div>
    </RouterLink>
  </div>

  <SnowPager v-model:page="page" :page-count="pageCount" />
</template>
