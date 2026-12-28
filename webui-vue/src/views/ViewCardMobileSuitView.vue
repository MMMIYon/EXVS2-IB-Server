<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import {
  recordsApi,
  type BattleHistorySummary,
  type CardBattleSummaryFull,
  type MobileSuitBattleRecord,
  type MobileSuitBattleStatsDto,
  type OfficialPlayerHeaderDto,
} from '@/api/records'
import BattleRecordCards from '@/components/BattleRecordCards.vue'
import BattleRecordStatsPanel from '@/components/BattleRecordStatsPanel.vue'
import OfficialPlayerHeader from '@/components/OfficialPlayerHeader.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import { buildMobileSuitRecordStats, resolveMsFamiliarityId } from '@/utils/battleRecordStats'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitCatalogFull extends LocalizedCatalogItem {
  Cost?: number
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  SeriesTC?: string
  SeriesTC2?: string
}

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const catalog = useCatalogStore()

const chipId = computed(() => String(route.params.chipId || ''))
const msId = computed(() => Number(route.params.msId || 0))

const loading = ref(true)
const error = ref<string | null>(null)
const summary = ref<CardBattleSummaryFull | null>(null)
const suitStats = ref<MobileSuitBattleStatsDto | null>(null)
const playerHeader = ref<OfficialPlayerHeaderDto | null>(null)
const msHistories = ref<BattleHistorySummary[]>([])
const mobileSuits = ref<MobileSuitCatalogFull[]>([])
const familiarity = ref<Array<{ Id: number; MinimumPoint: number }>>([])

const msInfo = computed(() => mobileSuits.value.find((x) => x.Id === msId.value))
const msName = computed(() => pickLocalizedValue(msInfo.value, locale.value) || `MS ${msId.value}`)

const msSeries = computed(() => {
  const item = msInfo.value
  if (!item) return ''
  switch (locale.value) {
    case 'ja':
      return item.SeriesJP || item.Series || ''
    case 'zh-Hans':
      return item.SeriesCN || item.Series || ''
    case 'zh-Hant':
      return item.SeriesTC || item.Series || ''
    case 'zh-Hant-TW':
      return item.SeriesTC2 || item.Series || ''
    default:
      return item.Series || ''
  }
})

const record = computed<MobileSuitBattleRecord>(
  () =>
    summary.value?.mobileSuits?.find((x) => x.mstMobileSuitId === msId.value) ?? {
      mstMobileSuitId: msId.value,
      battleCount: 0,
      winCount: 0,
      winRate: 0,
      masteryPoint: 0,
      givenDamage: 0,
      exBurstDamage: 0,
    },
)

const cost = computed(() => msInfo.value?.Cost ?? 0)
const masteryImageId = computed(() => resolveMsFamiliarityId(familiarity.value, record.value.masteryPoint))
const stats = computed(() => buildMobileSuitRecordStats(record.value, suitStats.value, cost.value))

async function load() {
  const code = auth.accessCode.trim()
  if (!code) {
    await router.replace('/SingularCardLogin')
    return
  }

  loading.value = true
  error.value = null
  try {
    const [msCat, famCat, sumRes, statRes, headerRes, histRes] = await Promise.all([
      catalog.load<MobileSuitCatalogFull[]>('mobileSuits').catch(() => []),
      catalog.load<Array<{ Id: number; MinimumPoint: number }>>('mobileSuitFamiliarity').catch(() => []),
      recordsApi.getBattleSummaryFull(code, chipId.value),
      recordsApi.getMobileSuitBattleStats(code, chipId.value, msId.value).catch(() => null),
      recordsApi.getOfficialHeader(code, chipId.value).catch(() => null),
      recordsApi.getRecentBattleHistories(code, chipId.value).catch(() => []),
    ])

    mobileSuits.value = msCat || []
    familiarity.value = famCat || []
    summary.value = sumRes
    suitStats.value = statRes
    playerHeader.value = headerRes
    msHistories.value = (histRes || [])
      .filter((h) => h.selfPlayer?.mobileSuitId === msId.value)
      .sort((a, b) => (b.playedAt || 0) - (a.playedAt || 0))
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch([chipId, msId], load)
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="pa-m">{{ error }}</li></ul>
  </div>

  <template v-else>
    <OfficialPlayerHeader v-if="playerHeader && playerHeader.cardId > 0" :header="playerHeader" />

    <h2>
      <p class="header-title"><span class="category-icon result"></span>{{ t('battle_records_tab_mobile_suit') }}</p>
    </h2>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <div class="official-mshero">
            <img class="official-mshero-img" :src="`/images/ms/icon/${msId}_0.webp`" alt="" />
            <div class="official-mshero-info">
              <p class="official-mshero-name">{{ msName }}</p>
              <p class="official-mshero-series">{{ msSeries }}</p>
              <div class="official-mshero-badges">
                <img :src="`/images/ui/cost/${cost}.webp`" alt="COST" />
                <img :src="`/images/ms/mastery/${masteryImageId}.webp`" alt="MASTERY" />
              </div>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <BattleRecordStatsPanel :stats="stats" :title="t('battle_records_ms_summary')" :show-cost-chart="false" />

    <div v-if="suitStats?.serverRanks && suitStats.serverRanks.totalPlayers > 0" class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('ms_server_ranks_title') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <dl class="official-detailline">
            <dt>{{ t('ms_rank_battles') }}</dt>
            <dd>#{{ suitStats.serverRanks.battles }} / {{ suitStats.serverRanks.totalPlayers }}</dd>
          </dl>
          <dl class="official-detailline">
            <dt>{{ t('ms_rank_wins') }}</dt>
            <dd>#{{ suitStats.serverRanks.wins }} / {{ suitStats.serverRanks.totalPlayers }}</dd>
          </dl>
          <dl class="official-detailline">
            <dt>{{ t('ms_rank_win_rate') }}</dt>
            <dd>#{{ suitStats.serverRanks.winRate }} / {{ suitStats.serverRanks.totalPlayers }}</dd>
          </dl>
          <dl class="official-detailline">
            <dt>{{ t('ms_rank_usage') }}</dt>
            <dd>#{{ suitStats.serverRanks.usage }} / {{ suitStats.serverRanks.totalPlayers }}</dd>
          </dl>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('battle_records_damage_title') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <dl class="official-detailline">
            <dt>{{ t('battle_records_stat_given_damage') }}</dt>
            <dd>{{ (record.givenDamage ?? 0).toLocaleString() }}</dd>
          </dl>
          <dl class="official-detailline">
            <dt>{{ t('battle_records_stat_ex_burst_damage') }}</dt>
            <dd>{{ (record.exBurstDamage ?? 0).toLocaleString() }}</dd>
          </dl>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('battle_records_ms_recent') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <p v-if="msHistories.length === 0" class="official-stat-note">{{ t('card_stats_no_data') }}</p>
          <BattleRecordCards v-else :summaries="msHistories" />
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodeURIComponent(chipId)}/ms`" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
