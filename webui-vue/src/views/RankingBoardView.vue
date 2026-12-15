<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { cardApi } from '@/api/card'
import { http } from '@/api/http'
import type { PortalResult } from '@/api/types'
import OfficialPlayerLevel from '@/components/OfficialPlayerLevel.vue'
import SnowPager from '@/components/SnowPager.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import { useToastStore } from '@/stores/toast'
import { classImage, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface RankingPage<T> {
  total: number
  items: T[]
  myRank?: T | null
}

interface ShopRankRow {
  rank: number
  name: string
  favouriteMsId: number
  totalPoints: number
  spotPoints: number
  classPoints: number
  wins: number
  loses: number
  winRate: number
}

interface ClassRankRow {
  rank: number
  name: string
  classId: number
  grade: number
  points: number
  wins: number
  loses: number
  winRate: number
}

interface GroupRankRow {
  rank: number
  groupId: number
  name: string
  points: number
  memberCount: number
  wins: number
  loses: number
  winRate: number
}

interface UsageRankRow {
  rank: number
  mstMobileSuitId: number
  name: string
  usageRate: number
  winRate: number
}

interface MsMasteryRankRow {
  rank: number
  name: string
  playerLevel: number
  badgeId: number
  usedCount: number
}

interface RouteScoreRankRow {
  rank: number
  name: string
  bestScore: number
}

interface RouteTimeRankRow {
  rank: number
  name: string
  bestTimeSeconds: number
  clearCount: number
}

const PAGE_SIZE = 20
const COST_TABS = [
  { value: 'all', label: '全COST' },
  { value: '3000', label: '3000' },
  { value: '2500', label: '2500' },
  { value: '2000', label: '2000' },
  { value: '1500', label: '1500' },
]

const { t, locale } = useI18n()
const route = useRoute()
const auth = useAuthStore()
const catalog = useCatalogStore()
const toast = useToastStore()

const kind = computed(() => String(route.params.kind || 'spot'))
const loading = ref(true)
const side = ref<'solo' | 'team'>('solo')
const costType = ref('all')
const period = ref('all')
const selectedMsId = ref(1)
const page = ref(1)
const msOptions = ref<Array<{ id: number; label: string }>>([])

const shopData = ref<RankingPage<ShopRankRow> | null>(null)
const classData = ref<RankingPage<ClassRankRow> | null>(null)
const groupData = ref<RankingPage<GroupRankRow> | null>(null)
const usageData = ref<RankingPage<UsageRankRow> | null>(null)
const masteryData = ref<RankingPage<MsMasteryRankRow> | null>(null)
const routeScoreData = ref<RankingPage<RouteScoreRankRow> | null>(null)
const routeTimeData = ref<RankingPage<RouteTimeRankRow> | null>(null)

const now = new Date()
const thisMonth = now.getMonth() + 1
const lastMonth = thisMonth === 1 ? 12 : thisMonth - 1

const supportsSideTabs = computed(() => kind.value === 'class-match' || kind.value === 'extreme')
const supportsCostFilter = computed(() => kind.value === 'ms-rate')
const supportsPeriodFilter = computed(() =>
  ['spot', 'class-match', 'extreme', 'group', 'ms-rate', 'ms-mastery'].includes(kind.value),
)

const pageTitleText = computed(() => {
  switch (kind.value) {
    case 'spot':
      return '店内综合'
    case 'class-match':
      return '段位战'
    case 'extreme':
      return 'Extreme ∞'
    case 'group':
      return '团队排行'
    case 'ms-rate':
      return '机体使用率'
    case 'ms-mastery':
      return '机体熟练度'
    case 'route-score':
      return 'VS.路线战高分'
    case 'route-time':
      return 'VS.路线战竞速'
    default:
      return '排行榜'
  }
})

const totalItems = computed(() => {
  switch (kind.value) {
    case 'spot':
      return shopData.value?.total ?? 0
    case 'class-match':
    case 'extreme':
      return classData.value?.total ?? 0
    case 'group':
      return groupData.value?.total ?? 0
    case 'ms-rate':
      return usageData.value?.total ?? 0
    case 'ms-mastery':
      return masteryData.value?.total ?? 0
    case 'route-score':
      return routeScoreData.value?.total ?? 0
    case 'route-time':
      return routeTimeData.value?.total ?? 0
    default:
      return 0
  }
})

const totalPages = computed(() => Math.max(1, Math.ceil(totalItems.value / PAGE_SIZE)))

function ordinalSuffix(rank: number): string {
  const mod100 = rank % 100
  if (mod100 === 11 || mod100 === 12 || mod100 === 13) return 'th'
  const mod10 = rank % 10
  if (mod10 === 1) return 'st'
  if (mod10 === 2) return 'nd'
  if (mod10 === 3) return 'rd'
  return 'th'
}

function formatRank(rank: number): string {
  return `${rank}${ordinalSuffix(rank)}`
}

function formatDuration(totalSec: number): string {
  const h = Math.floor(totalSec / 3600)
  const m = Math.floor((totalSec % 3600) / 60)
  const s = totalSec % 60
  if (h >= 1) {
    return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`
  }
  return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`
}

function authQuery(): string {
  if (!auth.accessCode || !auth.chipId) return ''
  return `&accessCode=${encodeURIComponent(auth.accessCode)}&chipId=${encodeURIComponent(auth.chipId)}`
}

async function loadMsOptions() {
  const allSuits = (await catalog.load<LocalizedCatalogItem[]>('mobileSuits').catch(() => [])) || []
  const map = new Map<number, LocalizedCatalogItem>()
  for (const m of allSuits) map.set(m.Id, m)

  const opts: Array<{ id: number; label: string }> = []
  const seen = new Set<number>()

  if (auth.accessCode && auth.chipId) {
    try {
      const favs = await cardApi.getAllFavouriteMs(auth.accessCode, auth.chipId)
      favs.forEach((f, idx) => {
        if (!f.msId || seen.has(f.msId)) return
        seen.add(f.msId)
        const tag = idx === 0 ? '[主]' : `[副${idx}]`
        opts.push({ id: f.msId, label: `${tag} ${pickLocalizedValue(map.get(f.msId), locale.value) || `MS ${f.msId}`}` })
      })
    } catch {
      // fallback
    }
  }

  for (const ms of [...allSuits].sort((a, b) => a.Id - b.Id)) {
    if (ms.Id >= 1 && ms.Id <= 1000 && !seen.has(ms.Id)) {
      seen.add(ms.Id)
      opts.push({ id: ms.Id, label: pickLocalizedValue(ms, locale.value) || `MS ${ms.Id}` })
    }
  }

  msOptions.value = opts
  if (opts.length > 0 && !opts.some((x) => x.id === selectedMsId.value)) {
    selectedMsId.value = opts[0].id
  }
}

async function loadRanking() {
  loading.value = true
  try {
    const aq = authQuery()
    switch (kind.value) {
      case 'spot': {
        const res = await http.get<PortalResult<RankingPage<ShopRankRow>>>(
          `/ui/portal/ranking/shop?period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        shopData.value = res?.data ?? null
        break
      }
      case 'class-match': {
        const res = await http.get<PortalResult<RankingPage<ClassRankRow>>>(
          `/ui/portal/ranking/class/${side.value}?period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        classData.value = res?.data ?? null
        break
      }
      case 'extreme': {
        const res = await http.get<PortalResult<RankingPage<ClassRankRow>>>(
          `/ui/portal/ranking/extreme/${side.value}?period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        classData.value = res?.data ?? null
        break
      }
      case 'group': {
        const res = await http.get<PortalResult<RankingPage<GroupRankRow>>>(
          `/ui/portal/ranking/group?period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        groupData.value = res?.data ?? null
        break
      }
      case 'ms-rate': {
        const res = await http.get<PortalResult<RankingPage<UsageRankRow>>>(
          `/ui/portal/usage/mobile-suit?costType=${costType.value}&period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}`,
        )
        usageData.value = res?.data ?? null
        break
      }
      case 'ms-mastery': {
        const res = await http.get<PortalResult<RankingPage<MsMasteryRankRow>>>(
          `/ui/portal/ranking/ms-usage?msId=${selectedMsId.value}&period=${period.value}&page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        masteryData.value = res?.data ?? null
        break
      }
      case 'route-score': {
        const res = await http.get<PortalResult<RankingPage<RouteScoreRankRow>>>(
          `/ui/portal/ranking/route-score?page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        routeScoreData.value = res?.data ?? null
        break
      }
      case 'route-time': {
        const res = await http.get<PortalResult<RankingPage<RouteTimeRankRow>>>(
          `/ui/portal/ranking/route-time?page=${page.value}&pageSize=${PAGE_SIZE}${aq}`,
        )
        routeTimeData.value = res?.data ?? null
        break
      }
    }
  } catch (e) {
    toast.error(e instanceof Error ? e.message : String(e))
  } finally {
    loading.value = false
  }
}

async function initForKind() {
  page.value = 1
  period.value = 'all'
  side.value = 'solo'
  costType.value = 'all'
  if (kind.value === 'ms-mastery') {
    await loadMsOptions()
  }
  await loadRanking()
}

async function changeSide(next: 'solo' | 'team') {
  if (side.value === next) return
  side.value = next
  page.value = 1
  await loadRanking()
}

async function changeCost(next: string) {
  if (costType.value === next) return
  costType.value = next
  page.value = 1
  await loadRanking()
}

async function reloadFromFirst() {
  page.value = 1
  await loadRanking()
}

async function onPageChange(next: number) {
  page.value = next
  await loadRanking()
}

onMounted(async () => {
  await auth.loadCurrentCard().catch(() => null)
  await initForKind()
})

watch(kind, initForKind)
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 ranking"></span>{{ pageTitleText }}</p>
  </h2>

  <div v-if="supportsSideTabs || supportsCostFilter || supportsPeriodFilter || kind === 'ms-mastery'" class="box">
    <ul>
      <li v-if="supportsSideTabs" class="item pa-m">
        <div class="segment-box">
          <label class="tab_label" :class="{ active: side === 'solo' }" @click="changeSide('solo')">
            <span class="label">单人</span>
          </label>
          <label class="tab_label" :class="{ active: side === 'team' }" @click="changeSide('team')">
            <span class="label">组队</span>
          </label>
        </div>
      </li>

      <li v-if="supportsCostFilter" class="item pa-m">
        <div class="segment-box fz-xs">
          <label
            v-for="tab in COST_TABS"
            :key="tab.value"
            class="tab_label"
            :class="{ active: costType === tab.value }"
            @click="changeCost(tab.value)"
          >
            <span class="label">{{ tab.label }}</span>
          </label>
        </div>
      </li>

      <li v-if="kind === 'ms-mastery'" class="item pa-m">
        <div class="ds-fx fx-va-c mb-m">
          <div class="w20 mr-ss">
            <img :src="`/images/ms/icon/${selectedMsId}_0.webp`" class="lazy item-icon-img" alt="" />
          </div>
          <div class="w80">
            <div class="select-box">
              <select v-model.number="selectedMsId" @change="reloadFromFirst">
                <option v-for="opt in msOptions" :key="opt.id" class="select-option" :value="opt.id">
                  {{ opt.label }}
                </option>
              </select>
            </div>
          </div>
        </div>
      </li>

      <li v-if="supportsPeriodFilter" class="item pa-m">
        <div class="select-box">
          <select v-model="period" @change="reloadFromFirst">
            <option class="select-option" value="all">总计（全期总榜）</option>
            <option class="select-option" value="thisMonth">{{ thisMonth }} 月的排行榜（本月）</option>
            <option class="select-option" value="lastMonth">{{ lastMonth }} 月的排行榜（上月）</option>
          </select>
        </div>
      </li>
    </ul>
  </div>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <template v-else>
    <!-- 我的排名 -->
    <div v-if="auth.chipId && kind !== 'ms-rate'" class="box">
      <h3>
        <p class="col-stand fw-b">{{ kind === 'group' ? '我的团队排名' : '我的排名' }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <template v-if="kind === 'spot'">
            <div v-if="shopData?.myRank" class="ds-fx fx-va-c">
              <div class="w30 fz-l fw-b col-stand">{{ formatRank(shopData.myRank.rank) }}</div>
              <div class="w70 ta-r">
                <p class="fz-l fw-b">{{ shopData.myRank.totalPoints.toLocaleString() }} <span class="col-sub fz-xs">pt</span></p>
                <p class="fz-xs col-sub">店内：{{ shopData.myRank.spotPoints.toLocaleString() }}pt ／ 排位：{{ shopData.myRank.classPoints.toLocaleString() }}pt</p>
                <p class="fz-xs">{{ (shopData.myRank.wins + shopData.myRank.loses).toLocaleString() }}战 {{ shopData.myRank.wins.toLocaleString() }}胜 {{ shopData.myRank.winRate.toFixed(1) }}％</p>
              </div>
            </div>
            <p v-else class="fz-s ta-c col-sub">圏外（暂无上榜记录）</p>
          </template>

          <template v-else-if="kind === 'class-match' || kind === 'extreme'">
            <div v-if="classData?.myRank" class="ds-fx fx-va-c">
              <div class="w25 fz-l fw-b col-stand">{{ formatRank(classData.myRank.rank) }}</div>
              <div class="w75 ta-r">
                <p class="fz-l fw-b">{{ classData.myRank.points.toLocaleString() }} <span class="col-sub fz-xs">pt</span></p>
                <p class="fz-xs">{{ (classData.myRank.wins + classData.myRank.loses).toLocaleString() }}战 {{ classData.myRank.wins.toLocaleString() }}胜 {{ classData.myRank.winRate.toFixed(1) }}％</p>
              </div>
            </div>
            <p v-else class="fz-s ta-c col-sub">圏外（暂无上榜记录）</p>
          </template>

          <template v-else-if="kind === 'group'">
            <div v-if="groupData?.myRank" class="ds-fx fx-va-c">
              <div class="w25 fz-l fw-b col-stand">{{ formatRank(groupData.myRank.rank) }}</div>
              <div class="w75 ta-r">
                <p class="fz-m fw-b">{{ groupData.myRank.name }}</p>
                <p class="fz-s">{{ groupData.myRank.points.toLocaleString() }} <span class="col-sub fz-xs">pt</span>（{{ groupData.myRank.wins }} 胜 / {{ groupData.myRank.winRate.toFixed(1) }}％）</p>
              </div>
            </div>
            <p v-else class="fz-s ta-c col-sub">未加入团队或暂无排名</p>
          </template>

          <template v-else-if="kind === 'ms-mastery'">
            <div v-if="masteryData?.myRank" class="ds-fx fx-va-c">
              <div class="w30 fz-l fw-b col-stand">{{ formatRank(masteryData.myRank.rank) }}</div>
              <div class="w70 ta-r fz-l fw-b">使用次数 {{ masteryData.myRank.usedCount.toLocaleString() }} <span class="col-sub fz-xs">回</span></div>
            </div>
            <p v-else class="fz-s ta-c col-sub">圏外（尚未使用该机体）</p>
          </template>

          <template v-else-if="kind === 'route-score'">
            <div v-if="routeScoreData?.myRank" class="ds-fx fx-va-c">
              <div class="w30 fz-l fw-b col-stand">{{ formatRank(routeScoreData.myRank.rank) }}</div>
              <div class="w70 ta-r fz-l fw-b">{{ routeScoreData.myRank.bestScore.toLocaleString() }} <span class="col-sub fz-xs">pt</span></div>
            </div>
            <p v-else class="fz-s ta-c col-sub">圏外（暂无路线战记录）</p>
          </template>

          <template v-else-if="kind === 'route-time'">
            <div v-if="routeTimeData?.myRank" class="ds-fx fx-va-c">
              <div class="w30 fz-l fw-b col-stand">{{ formatRank(routeTimeData.myRank.rank) }}</div>
              <div class="w70 ta-r">
                <p class="fz-l fw-b">{{ formatDuration(routeTimeData.myRank.bestTimeSeconds) }}</p>
                <p class="fz-xs col-sub">通关次数 {{ routeTimeData.myRank.clearCount }} 回</p>
              </div>
            </div>
            <p v-else class="fz-s ta-c col-sub">圏外（暂无路线战通关记录）</p>
          </template>
        </li>
      </ul>
    </div>

    <!-- 榜单主体 -->
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ pageTitleText }}</p>
      </h3>
      <ul>
        <li v-if="totalItems === 0" class="item pa-m">
          <p class="fz-s ta-c">暂无排行数据</p>
        </li>

        <template v-else-if="kind === 'spot' && shopData">
          <li
            v-for="row in shopData.items"
            :key="row.rank"
            class="item"
            :class="row.rank >= 1 && row.rank <= 3 ? `rank-band${row.rank}` : 'rank-band0'"
          >
            <div class="pa-m">
              <template v-if="row.rank >= 1 && row.rank <= 3">
                <div class="ds-fx fx-va-c fx-hz-s">
                  <div class="w20"><img class="lazy ranking-img" :src="`/images/ui/rank${row.rank}.png`" :alt="String(row.rank)" /></div>
                </div>
                <div class="ds-fx fx-va-s fx-hz-s">
                  <div class="w20 mr-ss"><div><img :src="`/images/ms/icon/${row.favouriteMsId}_0.webp`" class="lazy item-icon-img" alt="" /></div></div>
                  <div class="w80">
                    <div class="prompt-area"><p class="fz-s ellipsis">{{ row.name }}</p></div>
                    <div class="rank-official-detail">
                      <p class="col-stand fz-ll fw-b">{{ row.totalPoints.toLocaleString() }}<span class="col-sub fz-ss fw-n"> pt</span></p>
                      <div class="rank-official-stats fz-xs col-sub">{{ row.wins.toLocaleString() }}胜 / {{ (row.wins + row.loses).toLocaleString() }}战 / {{ row.winRate.toFixed(1) }}％</div>
                    </div>
                  </div>
                </div>
              </template>
              <div v-else class="ds-fx fx-va-c fx-hz-s">
                <div class="w20 ta-r mr-ss">
                  <span class="ranking0 fz-xl fw-b italic">{{ row.rank }}</span><span class="fz-s">{{ ordinalSuffix(row.rank) }}</span>
                </div>
                <div class="w80">
                  <div class="prompt-area"><p class="fz-s ellipsis">{{ row.name }}</p></div>
                  <div class="rank-official-detail">
                    <p class="col-stand fz-l fw-b">{{ row.totalPoints.toLocaleString() }}<span class="col-sub fz-ss fw-n"> pt</span></p>
                    <div class="rank-official-stats fz-xs col-sub">{{ row.wins.toLocaleString() }}胜 / {{ (row.wins + row.loses).toLocaleString() }}战 / {{ row.winRate.toFixed(1) }}％</div>
                  </div>
                </div>
              </div>
            </div>
          </li>
        </template>

        <template v-else-if="(kind === 'class-match' || kind === 'extreme') && classData">
          <li v-for="row in classData.items" :key="row.rank" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20 fz-l fw-b col-stand">{{ formatRank(row.rank) }}</div>
              <div class="w80">
                <div class="ds-fx fx-va-c">
                  <div class="w55 ds-fx fx-va-c" style="justify-content: flex-start">
                    <img v-if="classImage(row.classId, row.grade)" :src="classImage(row.classId, row.grade)!" class="lazy class-img mr-ss" alt="" />
                    <p class="fz-m fw-b ellipsis ta-l">{{ row.name }}</p>
                  </div>
                  <p class="w45 ta-r fz-m fw-b">{{ row.points.toLocaleString() }}<span class="col-sub fz-xs"> pt</span></p>
                </div>
                <p class="ta-r fz-xs col-sub">{{ (row.wins + row.loses).toLocaleString() }}战 {{ row.wins.toLocaleString() }}胜 {{ row.winRate.toFixed(1) }}％</p>
              </div>
            </div>
          </li>
        </template>

        <template v-else-if="kind === 'group' && groupData">
          <li v-for="row in groupData.items" :key="row.rank" class="item">
            <RouterLink :to="`/Group/Detail/${row.groupId}?from=${encodeURIComponent('Ranking/group')}`" class="right-arrow">
              <div class="ds-fx fx-va-c">
                <div class="w20 fz-l fw-b col-stand">{{ formatRank(row.rank) }}</div>
                <div class="w80">
                  <div class="ds-fx fx-va-c">
                    <p class="w60 fz-m fw-b ellipsis">{{ row.name }}</p>
                    <p class="w40 ta-r fz-m fw-b">{{ row.points.toLocaleString() }}<span class="col-sub fz-xs"> pt</span></p>
                  </div>
                  <p class="ta-r fz-xs col-sub">{{ row.memberCount }} 人 ／ {{ (row.wins + row.loses).toLocaleString() }}战 {{ row.wins.toLocaleString() }}胜 {{ row.winRate.toFixed(1) }}％</p>
                </div>
              </div>
            </RouterLink>
          </li>
        </template>

        <template v-else-if="kind === 'ms-rate' && usageData">
          <li
            v-for="row in usageData.items"
            :key="row.rank"
            class="item"
            :class="row.rank >= 1 && row.rank <= 3 ? `rank-band${row.rank}` : 'rank-band0'"
          >
            <div class="pa-m">
              <div class="ds-fx fx-va-c fx-hz-s">
                <div v-if="row.rank >= 1 && row.rank <= 3" class="w20">
                  <img class="lazy ranking-img" :src="`/images/ui/rank${row.rank}.png`" :alt="String(row.rank)" />
                </div>
                <div v-else class="w20 ta-r">
                  <span class="ranking0 fz-xl fw-b italic">{{ row.rank }}</span><span class="fz-s">{{ ordinalSuffix(row.rank) }}</span>
                </div>
              </div>
              <div class="ds-fx fx-va-s fx-hz-s">
                <div class="w20 mr-ss"><div><img :src="`/images/ms/icon/${row.mstMobileSuitId}_0.webp`" class="lazy item-icon-img" alt="" /></div></div>
                <div class="w80">
                  <div class="prompt-area"><p class="fz-s ellipsis">{{ row.name }}</p></div>
                  <dl class="ds-fx fx-va-b">
                    <dt class="col-sub fz-ss">使用率</dt>
                    <dd class="col-stand fz-ll fw-b">{{ row.usageRate.toFixed(1) }}<span class="col-sub fz-ss fw-n">％</span></dd>
                    <dt class="col-sub fz-ss">胜率</dt>
                    <dd class="fz-m fw-b">{{ row.winRate.toFixed(1) }}<span class="col-sub fz-ss fw-n">％</span></dd>
                  </dl>
                </div>
              </div>
            </div>
          </li>
        </template>

        <template v-else-if="kind === 'ms-mastery' && masteryData">
          <li v-for="row in masteryData.items" :key="row.rank" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20 fz-l fw-b col-stand">{{ formatRank(row.rank) }}</div>
              <div class="w50">
                <p class="fz-m fw-b ellipsis">{{ row.name }}</p>
                <div class="w50 mt-ss"><OfficialPlayerLevel :player-level-id="row.playerLevel" :badge-id="row.badgeId" /></div>
              </div>
              <div class="w30 ta-r fz-m fw-b">{{ row.usedCount.toLocaleString() }}<span class="col-sub fz-xs"> 回</span></div>
            </div>
          </li>
        </template>

        <template v-else-if="kind === 'route-score' && routeScoreData">
          <li v-for="row in routeScoreData.items" :key="row.rank" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20 fz-l fw-b col-stand">{{ formatRank(row.rank) }}</div>
              <div class="w45 fz-m fw-b ellipsis">{{ row.name }}</div>
              <div class="w35 ta-r fz-m fw-b">{{ row.bestScore.toLocaleString() }}<span class="col-sub fz-xs"> pt</span></div>
            </div>
          </li>
        </template>

        <template v-else-if="kind === 'route-time' && routeTimeData">
          <li v-for="row in routeTimeData.items" :key="row.rank" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20 fz-l fw-b col-stand">{{ formatRank(row.rank) }}</div>
              <div class="w40 fz-m fw-b ellipsis">{{ row.name }}</div>
              <div class="w40 ta-r">
                <p class="fz-m fw-b">{{ formatDuration(row.bestTimeSeconds) }}</p>
                <p class="fz-xs col-sub">通关 {{ row.clearCount }} 回</p>
              </div>
            </div>
          </li>
        </template>

        <li v-if="totalPages > 1" class="item pt-m pb-s">
          <div class="block control" style="width: 100%">
            <SnowPager :page="page" :page-count="totalPages" @update:page="onPageChange" />
          </div>
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Ranking" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
