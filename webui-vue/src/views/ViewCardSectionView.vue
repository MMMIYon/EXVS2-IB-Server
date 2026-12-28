<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import {
  recordsApi,
  type BattleHistorySummary,
  type CardBattlePeriodSummary,
  type CardBattleSummaryFull,
  type MobileSuitBattleRecord,
  type OfficialPlayerHeaderDto,
} from '@/api/records'
import BattleRecordStatsPanel from '@/components/BattleRecordStatsPanel.vue'
import OfficialPlayerHeader from '@/components/OfficialPlayerHeader.vue'
import SnowPager from '@/components/SnowPager.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import {
  buildBattleRecordStats,
  classPlateImage,
  resolveMsFamiliarityId,
  type BattleRecordScope,
} from '@/utils/battleRecordStats'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitCatalogItem extends LocalizedCatalogItem {
  Cost?: number
}

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const catalog = useCatalogStore()

const MS_PAGE_SIZE = 10

const chipId = computed(() => String(route.params.chipId || ''))
const section = computed(() => String(route.params.section || '').toLowerCase())
const msMode = computed(() => {
  const q = String(route.query.mode || '').trim().toLowerCase()
  return q || null
})

const isOverall = computed(() => ['overall', 'result', 'results'].includes(section.value))
const isClassMatch = computed(() => section.value === 'classmatch')
const isOffline = computed(() => section.value === 'offline')
const isMobileSuit = computed(() => ['ms', 'mobilesuit'].includes(section.value))

const scope = computed<BattleRecordScope>(() => {
  if (isClassMatch.value) return 'classmatch'
  if (isOffline.value) return 'offline'
  return 'overall'
})

const sectionTitle = computed(() => {
  if (isClassMatch.value) return t('battle_records_classmatch_title')
  if (isOffline.value) return t('battle_records_offline_title')
  if (isMobileSuit.value) {
    if (msMode.value === 'classmatch') return t('results_ms_classmatch_title')
    if (msMode.value === 'offline') return t('results_ms_offline_title')
    return t('battle_records_tab_mobile_suit')
  }
  return t('battle_records_overall_title')
})

const loading = ref(true)
const error = ref<string | null>(null)
const summary = ref<CardBattleSummaryFull | null>(null)
const periods = ref<CardBattlePeriodSummary | null>(null)
const playerHeader = ref<OfficialPlayerHeaderDto | null>(null)
const histories = ref<BattleHistorySummary[]>([])
const msRecords = ref<MobileSuitBattleRecord[]>([])
const mobileSuits = ref<MobileSuitCatalogItem[]>([])
const familiarity = ref<Array<{ Id: number; MinimumPoint: number }>>([])
const msPage = ref(1)

const msMap = computed(() => {
  const map = new Map<number, MobileSuitCatalogItem>()
  for (const item of mobileSuits.value) {
    map.set(item.Id, item)
  }
  return map
})

const currentStats = computed(() =>
  buildBattleRecordStats(
    summary.value,
    histories.value,
    scope.value,
    (msId) => msMap.value.get(msId)?.Cost ?? 0,
    periods.value,
  ),
)

const msSource = computed(() => (msMode.value ? msRecords.value : summary.value?.mobileSuits ?? []))
const msPageCount = computed(() => Math.max(1, Math.ceil(msSource.value.length / MS_PAGE_SIZE)))
const msPageItems = computed(() => msSource.value.slice((msPage.value - 1) * MS_PAGE_SIZE, msPage.value * MS_PAGE_SIZE))

function msName(msId: number): string {
  return pickLocalizedValue(msMap.value.get(msId), locale.value) || `MS ${msId}`
}

function masteryId(points: number): number {
  return resolveMsFamiliarityId(familiarity.value, points)
}

function openMobileSuit(msId: number) {
  router.push(`/Cards/ViewDetail/${encodeURIComponent(chipId.value)}/ms/${msId}`)
}

async function load() {
  if (!isOverall.value && !isClassMatch.value && !isOffline.value && !isMobileSuit.value) {
    await router.replace(`/Cards/ViewDetail/${encodeURIComponent(chipId.value)}`)
    return
  }

  const code = auth.accessCode.trim()
  if (!code) {
    await router.replace('/SingularCardLogin')
    return
  }

  loading.value = true
  error.value = null
  msPage.value = 1

  try {
    const [msCat, famCat, sumRes, perRes, headerRes, histRes, modeMsRes] = await Promise.all([
      catalog.load<MobileSuitCatalogItem[]>('mobileSuits').catch(() => []),
      catalog.load<Array<{ Id: number; MinimumPoint: number }>>('mobileSuitFamiliarity').catch(() => []),
      recordsApi.getBattleSummaryFull(code, chipId.value),
      recordsApi.getBattlePeriodSummary(code, chipId.value).catch(() => null),
      recordsApi.getOfficialHeader(code, chipId.value).catch(() => null),
      recordsApi.getRecentBattleHistories(code, chipId.value).catch(() => []),
      isMobileSuit.value && msMode.value ? recordsApi.getMobileSuitRecords(code, chipId.value, msMode.value).catch(() => []) : Promise.resolve([]),
    ])

    mobileSuits.value = msCat || []
    familiarity.value = famCat || []
    summary.value = sumRes
    periods.value = perRes
    playerHeader.value = headerRes
    histories.value = histRes || []
    msRecords.value = modeMsRes || []
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch([chipId, section, msMode], load)
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="pa-m">{{ error }}</li></ul>
  </div>

  <template v-else-if="summary">
    <OfficialPlayerHeader v-if="playerHeader && playerHeader.cardId > 0" :header="playerHeader" />

    <h2>
      <p class="header-title"><span class="category-icon result"></span>{{ sectionTitle }}</p>
    </h2>

    <div v-if="isMobileSuit" class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('card_stats_mobile_suits') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <p v-if="msSource.length === 0" class="official-stat-note">{{ t('card_stats_no_data') }}</p>
          <table v-else class="official-table official-table-clickable official-table-fixed">
            <colgroup>
              <col style="width: 42%" />
              <col style="width: 15%" />
              <col style="width: 9%" />
              <col style="width: 15%" />
              <col style="width: 14%" />
              <col style="width: 5%" />
            </colgroup>
            <thead>
              <tr>
                <th>{{ t('card_stats_ms') }}</th>
                <th style="text-align: center">{{ t('card_stats_battle_count') }}</th>
                <th style="text-align: center">{{ t('card_stats_win_count') }}</th>
                <th style="text-align: center">{{ t('card_stats_win_rate') }}</th>
                <th style="text-align: center">{{ t('card_stats_mastery') }}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="ms in msPageItems" :key="ms.mstMobileSuitId" @click="openMobileSuit(ms.mstMobileSuitId)">
                <td>
                  <div class="official-ms-cell">
                    <img :src="`/images/ms/icon/${ms.mstMobileSuitId}_0.webp`" alt="" />
                    <span class="official-ms-name" :title="msName(ms.mstMobileSuitId)">{{ msName(ms.mstMobileSuitId) }}</span>
                  </div>
                </td>
                <td style="text-align: center">{{ ms.battleCount }}</td>
                <td style="text-align: center">{{ ms.winCount }}</td>
                <td style="text-align: center">{{ (ms.winRate ?? 0).toFixed(2) }}%</td>
                <td style="text-align: center">
                  <img class="official-mastery-icon" :src="`/images/ms/mastery/${masteryId(ms.masteryPoint)}.webp`" alt="" />
                </td>
                <td class="official-table-chevron">›</td>
              </tr>
            </tbody>
          </table>

          <SnowPager v-if="msPageCount > 1" v-model:page="msPage" :page-count="msPageCount" />
        </li>
      </ul>
    </div>

    <template v-else>
      <div v-if="isClassMatch" class="box">
        <h3>
          <p class="col-stand fw-b">{{ t('battle_records_classmatch_class') }}</p>
        </h3>
        <ul>
          <li class="item pa-m">
            <div class="official-classplate-row">
              <div class="official-classplate">
                <p class="official-classplate-label">{{ t('battle_records_solo') }}</p>
                <div class="official-classplate-img">
                  <img :src="classPlateImage(summary.soloClass?.classId ?? 0, summary.soloClass?.grade ?? 1, false)" alt="" />
                </div>
                <p class="official-classplate-rate">
                  {{ t('battle_records_rate') }}
                  <span>{{ Math.round(summary.soloClass?.rate ?? 0) }}</span>
                </p>
              </div>
              <div class="official-classplate">
                <p class="official-classplate-label">{{ t('battle_records_team') }}</p>
                <div class="official-classplate-img">
                  <img :src="classPlateImage(summary.teamClass?.classId ?? 0, summary.teamClass?.grade ?? 1, true)" alt="" />
                </div>
                <p class="official-classplate-rate">
                  {{ t('battle_records_rate') }}
                  <span>{{ Math.round(summary.teamClass?.rate ?? 0) }}</span>
                </p>
              </div>
            </div>
          </li>
        </ul>
      </div>

      <BattleRecordStatsPanel :stats="currentStats" :title="sectionTitle" />

      <div v-if="isOverall" class="box">
        <h3>
          <p class="col-stand fw-b">{{ t('card_stats_title') }}</p>
        </h3>
        <ul>
          <li class="item pa-m">
            <table class="official-table">
              <thead>
                <tr>
                  <th>{{ t('card_stats_mode') }}</th>
                  <th style="text-align: center">{{ t('card_stats_battle_count') }}</th>
                  <th style="text-align: center">{{ t('card_stats_win_count') }}</th>
                  <th style="text-align: center">{{ t('card_stats_win_rate') }}</th>
                </tr>
              </thead>
              <tbody>
                <tr>
                  <td>{{ t('card_stats_offline_solo') }}</td>
                  <td style="text-align: center">{{ summary.offlineSolo?.battleCount ?? 0 }}</td>
                  <td style="text-align: center">{{ summary.offlineSolo?.winCount ?? 0 }}</td>
                  <td style="text-align: center">{{ (summary.offlineSolo?.winRate ?? 0).toFixed(2) }}%</td>
                </tr>
                <tr>
                  <td>{{ t('card_stats_offline_team') }}</td>
                  <td style="text-align: center">{{ summary.offlineTeam?.battleCount ?? 0 }}</td>
                  <td style="text-align: center">{{ summary.offlineTeam?.winCount ?? 0 }}</td>
                  <td style="text-align: center">{{ (summary.offlineTeam?.winRate ?? 0).toFixed(2) }}%</td>
                </tr>
                <tr>
                  <td>{{ t('card_stats_class_solo') }}</td>
                  <td style="text-align: center">{{ summary.classMatchSolo?.battleCount ?? 0 }}</td>
                  <td style="text-align: center">{{ summary.classMatchSolo?.winCount ?? 0 }}</td>
                  <td style="text-align: center">{{ (summary.classMatchSolo?.winRate ?? 0).toFixed(2) }}%</td>
                </tr>
                <tr>
                  <td>{{ t('card_stats_class_team') }}</td>
                  <td style="text-align: center">{{ summary.classMatchTeam?.battleCount ?? 0 }}</td>
                  <td style="text-align: center">{{ summary.classMatchTeam?.winCount ?? 0 }}</td>
                  <td style="text-align: center">{{ (summary.classMatchTeam?.winRate ?? 0).toFixed(2) }}%</td>
                </tr>
              </tbody>
            </table>
          </li>
        </ul>
      </div>
    </template>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodeURIComponent(chipId)}`" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
