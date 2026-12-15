<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import SnowPager from './SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'
import { getCostClass, getMasteryClass, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

export interface AggregatedMobileSuit extends LocalizedCatalogItem {
  Cost: number
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  SeriesTC?: string
  SeriesTC2?: string
  masteryPoint: number
  totalBattleCount: number
  winCount: number
  winRate: number
}

const props = withDefaults(
  defineProps<{
    mobileSuits: AggregatedMobileSuit[]
    selectedMsId?: number
    excludeZero?: boolean
  }>(),
  {
    selectedMsId: 0,
    excludeZero: true,
  },
)

const emit = defineEmits<{
  select: [msId: number]
}>()

const { locale } = useI18n()
const catalog = useCatalogStore()

const ALL_COSTS = [1500, 2000, 2500, 3000]
const PAGE_SIZE = 20

const sortMode = ref<'id' | 'costDesc' | 'costAsc' | 'masteryDesc' | 'battleDesc'>('id')
const selectedCosts = ref<number[]>([])
const selectedSeries = ref<string[]>([])
const keyword = ref('')
const page = ref(1)

const showFilter = ref(false)
const draftCosts = ref<number[]>([])
const draftSeries = ref<string[]>([])
const draftKeyword = ref('')
const seriesLogoMap = ref<Map<string, string>>(new Map())

function getSeriesName(ms: AggregatedMobileSuit): string {
  const picked =
    locale.value === 'ja'
      ? ms.SeriesJP
      : locale.value === 'zh-Hans'
        ? ms.SeriesCN
        : locale.value === 'zh-Hant'
          ? ms.SeriesTC
          : locale.value === 'zh-Hant-TW'
            ? ms.SeriesTC2
            : ms.Series
  return picked || ms.Series || ''
}

function getMsName(ms: AggregatedMobileSuit): string {
  return pickLocalizedValue(ms, locale.value) || `MS ${ms.Id}`
}

const baseSuits = computed(() =>
  props.mobileSuits.filter((ms) => (!props.excludeZero || ms.Id > 0) && ms.Id < 50001),
)

const availableSeries = computed(() => {
  const seen = new Set<string>()
  const list: string[] = []
  for (const ms of baseSuits.value) {
    const s = getSeriesName(ms)
    if (s && !seen.has(s)) {
      seen.add(s)
      list.push(s)
    }
  }
  return list
})

const filtered = computed(() => {
  let list = baseSuits.value
  if (selectedCosts.value.length > 0) {
    const set = new Set(selectedCosts.value)
    list = list.filter((m) => set.has(m.Cost))
  }
  if (selectedSeries.value.length > 0) {
    const set = new Set(selectedSeries.value)
    list = list.filter((m) => set.has(getSeriesName(m)))
  }
  const kw = keyword.value.trim().toLowerCase()
  if (kw) {
    list = list.filter(
      (m) =>
        getMsName(m).toLowerCase().includes(kw) ||
        (m.Value || '').toLowerCase().includes(kw) ||
        (m.ValueJP || '').toLowerCase().includes(kw) ||
        getSeriesName(m).toLowerCase().includes(kw),
    )
  }

  const copy = [...list]
  switch (sortMode.value) {
    case 'costDesc':
      copy.sort((a, b) => b.Cost - a.Cost || a.Id - b.Id)
      break
    case 'costAsc':
      copy.sort((a, b) => a.Cost - b.Cost || a.Id - b.Id)
      break
    case 'masteryDesc':
      copy.sort((a, b) => b.masteryPoint - a.masteryPoint || a.Id - b.Id)
      break
    case 'battleDesc':
      copy.sort((a, b) => b.totalBattleCount - a.totalBattleCount || a.Id - b.Id)
      break
    default:
      copy.sort((a, b) => a.Id - b.Id)
  }
  return copy
})

const pageCount = computed(() => Math.max(1, Math.ceil(filtered.value.length / PAGE_SIZE)))
const pageItems = computed(() => filtered.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

const hasAnyDraft = computed(
  () => draftCosts.value.length > 0 || draftSeries.value.length > 0 || Boolean(draftKeyword.value.trim()),
)

function openFilter() {
  draftCosts.value = [...selectedCosts.value]
  draftSeries.value = [...selectedSeries.value]
  draftKeyword.value = keyword.value
  showFilter.value = true
}

function toggleCost(c: number) {
  const idx = draftCosts.value.indexOf(c)
  if (idx >= 0) draftCosts.value.splice(idx, 1)
  else draftCosts.value.push(c)
}

function toggleSeries(s: string) {
  const idx = draftSeries.value.indexOf(s)
  if (idx >= 0) draftSeries.value.splice(idx, 1)
  else draftSeries.value.push(s)
}

function toggleAllDraft() {
  if (hasAnyDraft.value) {
    draftCosts.value = []
    draftSeries.value = []
    draftKeyword.value = ''
  } else {
    draftCosts.value = [...ALL_COSTS]
    draftSeries.value = [...availableSeries.value]
  }
}

function applyFilter() {
  selectedCosts.value = [...draftCosts.value]
  selectedSeries.value = [...draftSeries.value]
  keyword.value = draftKeyword.value
  page.value = 1
  showFilter.value = false
}

onMounted(async () => {
  try {
    const fight = await catalog.load<{
      series?: Array<{ seriesId: number; logo: string }>
      suits?: Array<{ msId: number; seriesId: number }>
    }>('msFighting')
    if (fight?.series && fight?.suits) {
      const logoById = new Map<number, string>()
      for (const s of fight.series) {
        if (s.logo) logoById.set(s.seriesId, s.logo.startsWith('/') ? s.logo : `/${s.logo}`)
      }
      const map = new Map<string, string>()
      for (const suit of fight.suits) {
        const ms = props.mobileSuits.find((x) => x.Id === suit.msId)
        const logo = logoById.get(suit.seriesId)
        if (ms && logo) {
          const name = getSeriesName(ms)
          if (name && !map.has(name)) map.set(name, logo)
        }
      }
      seriesLogoMap.value = map
    }
  } catch {
    // ignore optional logos
  }
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">全机体一览</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="ds-fx">
          <div class="w35 mr-s">
            <button type="button" class="btn-base popup-modal mr-s" @click="openFilter">
              筛选<span class="popup-icon"></span>
            </button>
          </div>
          <div class="w65 select-box">
            <select v-model="sortMode" @change="page = 1">
              <option class="select-option" value="id">默认排序</option>
              <option class="select-option" value="masteryDesc">熟练度降序</option>
              <option class="select-option" value="battleDesc">使用场次降序</option>
              <option class="select-option" value="costDesc">COST 降序</option>
              <option class="select-option" value="costAsc">COST 升序</option>
            </select>
          </div>
        </div>
      </li>

      <li v-if="pageItems.length === 0" class="item pa-m">
        <p class="ta-c fz-s">无匹配机体</p>
      </li>

      <li v-for="ms in pageItems" :key="ms.Id" class="item pa-m">
        <div class="ds-fx fx-va-c">
          <div class="w20">
            <img :src="`/images/ms/icon/${ms.Id}_0.webp`" class="item-icon-img" alt="" loading="lazy" />
            <span class="mastery" :class="getMasteryClass(ms.masteryPoint)"></span>
          </div>
          <div class="w65 mx-ss">
            <div class="ds-ib va-m" :class="getCostClass(ms.Cost)"></div>
            <div class="prompt-area">
              <p>{{ getMsName(ms) }}</p>
            </div>
            <div class="ta-r fz-m">
              {{ ms.totalBattleCount.toLocaleString() }}<span class="col-sub fz-ss">战</span>
              {{ ms.winCount.toLocaleString() }}<span class="col-sub fz-ss">胜</span>
              {{ (ms.winRate || 0).toFixed(1) }}<span class="col-sub fz-ss">％</span>
            </div>
          </div>
          <div class="w15">
            <button
              type="button"
              class="btn-base"
              :class="{ disabled: ms.Id === props.selectedMsId }"
              :disabled="ms.Id === props.selectedMsId"
              @click="emit('select', ms.Id)"
            >
              选择
            </button>
          </div>
        </div>
      </li>

      <li v-if="pageCount > 1" class="item pt-m pb-s">
        <div class="block control" style="width: 100%">
          <SnowPager v-model:page="page" :page-count="pageCount" />
        </div>
      </li>
    </ul>
  </div>

  <div v-if="showFilter" class="snow-modal-backdrop" @click="showFilter = false">
    <div class="snow-modal-panel filter-panel" @click.stop>
      <div class="box">
        <h3 class="col-stand fw-b"><p>筛选</p></h3>
        <ul>
          <li class="item pt-ll pb-m px-m">
            <div class="mb-ll">
              <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">COST选择</h4>
              <div class="official-filter-cost-grid">
                <button
                  v-for="c in ALL_COSTS"
                  :key="c"
                  type="button"
                  class="official-filter-tile"
                  :class="{ selected: draftCosts.includes(c) }"
                  @click="toggleCost(c)"
                >
                  <div class="ds-ib va-m" :class="getCostClass(c)"></div>
                </button>
              </div>
            </div>

            <div class="mb-ll series-block">
              <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">系列选择</h4>
              <div class="official-filter-series-grid">
                <button
                  v-for="s in availableSeries"
                  :key="s"
                  type="button"
                  class="official-filter-tile"
                  :class="{ selected: draftSeries.includes(s) }"
                  @click="toggleSeries(s)"
                >
                  <img v-if="seriesLogoMap.get(s)" :src="seriesLogoMap.get(s)" :alt="s" class="ms-series-tile-logo" />
                  <span v-else>{{ s }}</span>
                </button>
              </div>
            </div>

            <div class="mb-m">
              <input v-model="draftKeyword" type="text" class="input-txt" placeholder="输入机体 / 系列关键字..." />
            </div>

            <div class="pr-s mb-m">
              <button type="button" class="btn-base thin" @click="toggleAllDraft">
                {{ hasAnyDraft ? '清空筛选（全部显示）' : '全选全部COST与系列' }}
              </button>
            </div>

            <div class="magic-box ds-fx fx-va-c pa-m">
              <button type="button" class="btn-base mr-s" @click="applyFilter">确定</button>
              <button type="button" class="btn-base denial ml-s" @click="showFilter = false">取消</button>
            </div>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
