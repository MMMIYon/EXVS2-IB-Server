<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useCatalogStore } from '@/stores/catalog'
import { getCostClass, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitCatalogFull extends LocalizedCatalogItem {
  Pilot?: string
  PilotJP?: string
  PilotCN?: string
  PilotTC?: string
  PilotTC2?: string
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  SeriesTC?: string
  SeriesTC2?: string
}

interface MsFightingSeries {
  seriesId: number
  logo: string
}

interface MsFightingSuit {
  slug: string
  msId: number
  seriesId: number
  cost: number
  nameJp: string
  pilotJp: string
  msImage: string
}

interface MsFightingCatalog {
  series: MsFightingSeries[]
  suits: MsFightingSuit[]
}

const ALL_COSTS = [1500, 2000, 2500, 3000]

const { t, locale } = useI18n()
const catalog = useCatalogStore()

const loading = ref(true)
const fightingCatalog = ref<MsFightingCatalog>({ series: [], suits: [] })
const mobileSuits = ref<MobileSuitCatalogFull[]>([])

const sortMode = ref<'1' | '2' | '3'>('1')
const selectedCosts = ref<number[]>([])
const selectedSeriesIds = ref<number[]>([])
const keyword = ref('')

const showFilterModal = ref(false)
const draftCosts = ref<number[]>([])
const draftSeriesIds = ref<number[]>([])
const draftKeyword = ref('')

const msMap = computed(() => {
  const map = new Map<number, MobileSuitCatalogFull>()
  for (const m of mobileSuits.value) map.set(m.Id, m)
  return map
})

function assetUrl(path?: string): string {
  if (!path) return ''
  if (path.startsWith('http://') || path.startsWith('https://') || path.startsWith('/')) return path
  return `/${path}`
}

function displayName(suit: MsFightingSuit): string {
  if (suit.msId > 0) {
    const local = pickLocalizedValue(msMap.value.get(suit.msId), locale.value)
    if (local && local !== '-' && local !== '?') return local
  }
  return suit.nameJp
}

function displayPilot(suit: MsFightingSuit): string {
  const m = suit.msId > 0 ? msMap.value.get(suit.msId) : undefined
  if (m) {
    const picked =
      locale.value === 'ja'
        ? m.PilotJP
        : locale.value === 'zh-Hans'
          ? m.PilotCN
          : locale.value === 'zh-Hant'
            ? m.PilotTC
            : locale.value === 'zh-Hant-TW'
              ? m.PilotTC2
              : m.Pilot
    if (picked && picked !== '-' && picked !== '?') return picked
  }
  return suit.pilotJp
}

function displaySeriesName(suit: MsFightingSuit): string {
  const m = suit.msId > 0 ? msMap.value.get(suit.msId) : undefined
  if (m) {
    const picked =
      locale.value === 'ja'
        ? m.SeriesJP
        : locale.value === 'zh-Hans'
          ? m.SeriesCN
          : locale.value === 'zh-Hant'
            ? m.SeriesTC
            : locale.value === 'zh-Hant-TW'
              ? m.SeriesTC2
              : m.Series
    if (picked && picked !== '-' && picked !== '?') return picked
  }
  return `Series #${suit.seriesId}`
}

const availableSeries = computed(() => {
  const result: Array<{ seriesId: number; logo: string; label: string }> = []
  for (const ser of fightingCatalog.value.series || []) {
    const sample = (fightingCatalog.value.suits || []).find((s) => s.seriesId === ser.seriesId)
    if (!sample) continue
    result.push({
      seriesId: ser.seriesId,
      logo: assetUrl(ser.logo),
      label: displaySeriesName(sample),
    })
  }
  return result
})

const filteredSuits = computed(() => {
  let list = fightingCatalog.value.suits || []
  if (selectedCosts.value.length > 0) {
    const set = new Set(selectedCosts.value)
    list = list.filter((s) => set.has(s.cost))
  }
  if (selectedSeriesIds.value.length > 0) {
    const set = new Set(selectedSeriesIds.value)
    list = list.filter((s) => set.has(s.seriesId))
  }
  const kw = keyword.value.trim().toLowerCase()
  if (kw) {
    list = list.filter(
      (s) =>
        displayName(s).toLowerCase().includes(kw) ||
        (s.nameJp || '').toLowerCase().includes(kw) ||
        displayPilot(s).toLowerCase().includes(kw) ||
        (s.pilotJp || '').toLowerCase().includes(kw) ||
        displaySeriesName(s).toLowerCase().includes(kw),
    )
  }

  if (sortMode.value === '2') return [...list].sort((a, b) => b.cost - a.cost)
  if (sortMode.value === '3') return [...list].sort((a, b) => a.cost - b.cost)
  return list
})

const groupedBySeries = computed(() => {
  const map = new Map<number, MsFightingSuit[]>()
  for (const s of filteredSuits.value) {
    const arr = map.get(s.seriesId) || []
    arr.push(s)
    map.set(s.seriesId, arr)
  }
  return (fightingCatalog.value.series || [])
    .map((ser) => ({
      seriesId: ser.seriesId,
      logo: assetUrl(ser.logo),
      suits: map.get(ser.seriesId) || [],
    }))
    .filter((g) => g.suits.length > 0)
})

const hasAnyDraftFilter = computed(
  () => draftCosts.value.length > 0 || draftSeriesIds.value.length > 0 || Boolean(draftKeyword.value.trim()),
)

function openFilterModal() {
  draftCosts.value = [...selectedCosts.value]
  draftSeriesIds.value = [...selectedSeriesIds.value]
  draftKeyword.value = keyword.value
  showFilterModal.value = true
}

function toggleDraftCost(cost: number) {
  const idx = draftCosts.value.indexOf(cost)
  if (idx >= 0) draftCosts.value.splice(idx, 1)
  else draftCosts.value.push(cost)
}

function toggleDraftSeries(seriesId: number) {
  const idx = draftSeriesIds.value.indexOf(seriesId)
  if (idx >= 0) draftSeriesIds.value.splice(idx, 1)
  else draftSeriesIds.value.push(seriesId)
}

function toggleSelectAllFilter() {
  if (hasAnyDraftFilter.value) {
    draftCosts.value = []
    draftSeriesIds.value = []
    draftKeyword.value = ''
  } else {
    draftCosts.value = [...ALL_COSTS]
    draftSeriesIds.value = availableSeries.value.map((x) => x.seriesId)
  }
}

function applyFilter() {
  selectedCosts.value = [...draftCosts.value]
  selectedSeriesIds.value = [...draftSeriesIds.value]
  keyword.value = draftKeyword.value
  showFilterModal.value = false
}

onMounted(async () => {
  try {
    const [msCat, fightCat] = await Promise.all([
      catalog.load<MobileSuitCatalogFull[]>('mobileSuits').catch(() => []),
      catalog.load<MsFightingCatalog>('msFighting').catch(() => ({ series: [], suits: [] })),
    ])
    mobileSuits.value = msCat || []
    fightingCatalog.value = fightCat || { series: [], suits: [] }
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 ms-type"></span>{{ t('s_ms_fighting') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p class="col-stand fw-b">{{ t('s_ms_fighting') }}</p></h3>
    <ul><li class="item pa-m">Loading...</li></ul>
  </div>

  <div v-else class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('s_ms_fighting') }}</p>
    </h3>
    <ul>
      <li class="item pa-m">
        <div class="ds-fx">
          <div class="w35 mr-s">
            <button type="button" class="btn-base popup-modal mr-s" @click="openFilterModal">
              筛选<span class="popup-icon"></span>
            </button>
          </div>
          <div class="w65 select-box">
            <select v-model="sortMode">
              <option class="select-option" value="1">按作品分组（默认）</option>
              <option class="select-option" value="2">COST 降序</option>
              <option class="select-option" value="3">COST 升序</option>
            </select>
          </div>
        </div>
      </li>

      <li v-if="filteredSuits.length === 0" class="item pa-m">
        <div class="no-results pa-m ta-c">无匹配机体</div>
      </li>

      <template v-else-if="sortMode === '1'">
        <li v-for="group in groupedBySeries" :id="`series-${group.seriesId}`" :key="group.seriesId" class="item pa-m">
          <div v-if="group.logo" class="prompt-area py-m mb-s ta-c">
            <div>
              <img :src="group.logo" class="w25" loading="lazy" alt="" />
            </div>
          </div>
          <div class="ms-fighting-thumb-grid">
            <RouterLink
              v-for="suit in group.suits"
              :key="suit.slug"
              :to="`/MobileSuits/${encodeURIComponent(suit.slug)}`"
              class="ms-fighting-thumb-card"
              :title="displayName(suit)"
            >
              <img
                v-if="suit.msId > 0"
                :src="`/images/ms/thumbnail/${suit.msId}.webp`"
                :alt="displayName(suit)"
                loading="lazy"
                class="ms-fighting-thumb-img"
              />
              <div v-else class="ms-fighting-thumb-fallback">
                <img :src="assetUrl(suit.msImage)" :alt="displayName(suit)" loading="lazy" />
                <span class="ms-fighting-thumb-label ellipsis">{{ displayName(suit) }}</span>
              </div>
            </RouterLink>
          </div>
        </li>
      </template>

      <li v-else class="item pa-m">
        <div class="ms-fighting-thumb-grid">
          <RouterLink
            v-for="suit in filteredSuits"
            :key="suit.slug"
            :to="`/MobileSuits/${encodeURIComponent(suit.slug)}`"
            class="ms-fighting-thumb-card"
            :title="displayName(suit)"
          >
            <img
              v-if="suit.msId > 0"
              :src="`/images/ms/thumbnail/${suit.msId}.webp`"
              :alt="displayName(suit)"
              loading="lazy"
              class="ms-fighting-thumb-img"
            />
            <div v-else class="ms-fighting-thumb-fallback">
              <img :src="assetUrl(suit.msImage)" :alt="displayName(suit)" loading="lazy" />
              <span class="ms-fighting-thumb-label ellipsis">{{ displayName(suit) }}</span>
            </div>
          </RouterLink>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>

  <div v-if="showFilterModal" class="snow-modal-backdrop" @click="showFilterModal = false">
    <div class="snow-modal-panel filter-panel" @click.stop>
      <div class="box">
        <h3 class="col-stand fw-b"><p>筛选</p></h3>
        <ul>
          <li class="item pt-ll pb-m px-m">
            <div class="mb-ll">
              <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">COST选择</h4>
              <div class="official-filter-cost-grid">
                <button
                  v-for="cost in ALL_COSTS"
                  :key="cost"
                  type="button"
                  class="official-filter-tile"
                  :class="{ selected: draftCosts.includes(cost) }"
                  @click="toggleDraftCost(cost)"
                >
                  <div class="ds-ib va-m" :class="getCostClass(cost)"></div>
                </button>
              </div>
            </div>

            <div class="mb-ll series-block">
              <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">系列选择</h4>
              <div class="official-filter-series-grid">
                <button
                  v-for="ser in availableSeries"
                  :key="ser.seriesId"
                  type="button"
                  class="official-filter-tile"
                  :class="{ selected: draftSeriesIds.includes(ser.seriesId) }"
                  @click="toggleDraftSeries(ser.seriesId)"
                >
                  <img v-if="ser.logo" :src="ser.logo" :alt="ser.label" class="ms-series-tile-logo" />
                  <span v-else>{{ ser.label }}</span>
                </button>
              </div>
            </div>

            <div class="mb-m">
              <input v-model="draftKeyword" type="text" class="input-txt" placeholder="输入机体 / 机师 / 系列关键字..." />
            </div>

            <div class="pr-s mb-m">
              <button type="button" class="btn-base thin" @click="toggleSelectAllFilter">
                {{ hasAnyDraftFilter ? '清空筛选（全部显示）' : '全选全部COST与系列' }}
              </button>
            </div>

            <div class="magic-box ds-fx fx-va-c pa-m">
              <button type="button" class="btn-base mr-s" @click="applyFilter">确定</button>
              <button type="button" class="btn-base denial ml-s" @click="showFilterModal = false">取消</button>
            </div>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
