<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import SnowPager from '@/components/SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

export interface BgmCatalogItem extends LocalizedCatalogItem {
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  SeriesTC?: string
  SeriesTC2?: string
}

const props = withDefaults(
  defineProps<{
    bgms: BgmCatalogItem[]
    selectedBgmId?: number
  }>(),
  {
    selectedBgmId: -1,
  },
)

const emit = defineEmits<{
  select: [bgmId: number]
  cancel: []
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()

const PAGE_SIZE = 20

const showFilter = ref(false)
const search = ref('')
const page = ref(1)
const activeSeries = ref<string[]>([])
const draftSeries = ref<string[]>([])
const draftKeyword = ref('')
const seriesLogoMap = ref<Map<string, string>>(new Map())

onMounted(async () => {
  try {
    const [fight, suits] = await Promise.all([
      catalog.load<{
        series?: Array<{ seriesId: number; logo: string }>
        suits?: Array<{ msId: number; seriesId: number }>
      }>('msFighting'),
      catalog.load<
        Array<{
          Id: number
          Series?: string
          SeriesJP?: string
          SeriesCN?: string
          SeriesTC?: string
          SeriesTC2?: string
        }>
      >('mobileSuits'),
    ])
    if (fight?.series && fight?.suits && suits?.length) {
      const logoById = new Map<number, string>()
      for (const s of fight.series) {
        if (s.logo) logoById.set(s.seriesId, s.logo.startsWith('/') ? s.logo : `/${s.logo}`)
      }
      const msById = new Map(suits.map((m) => [m.Id, m]))
      const map = new Map<string, string>()
      for (const suit of fight.suits) {
        const ms = msById.get(suit.msId)
        const logo = logoById.get(suit.seriesId)
        if (!ms || !logo) continue
        for (const name of [ms.Series, ms.SeriesJP, ms.SeriesCN, ms.SeriesTC, ms.SeriesTC2]) {
          const trimmed = name?.trim()
          if (trimmed && !map.has(trimmed)) map.set(trimmed, logo)
        }
      }
      seriesLogoMap.value = map
    }
  } catch {
    // ignore optional logos
  }
})

function getTitle(item: BgmCatalogItem): string {
  return pickLocalizedValue(item, locale.value) || `BGM #${item.Id}`
}

function getSeries(item: BgmCatalogItem): string {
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
}

const availableSeries = computed(() => {
  const set = new Set<string>()
  for (const b of props.bgms) {
    const s = getSeries(b).trim()
    if (s) set.add(s)
  }
  return Array.from(set)
})

const hasAnyDraftFilter = computed(() => draftSeries.value.length > 0 || draftKeyword.value.trim().length > 0)

function openFilter() {
  draftSeries.value = [...activeSeries.value]
  draftKeyword.value = search.value
  showFilter.value = true
}

function toggleDraftSeries(series: string) {
  const idx = draftSeries.value.indexOf(series)
  if (idx >= 0) draftSeries.value.splice(idx, 1)
  else draftSeries.value.push(series)
}

function toggleSelectAllFilter() {
  if (hasAnyDraftFilter.value) {
    draftSeries.value = []
    draftKeyword.value = ''
  } else {
    draftSeries.value = [...availableSeries.value]
  }
}

function applyFilter() {
  activeSeries.value = [...draftSeries.value]
  search.value = draftKeyword.value
  page.value = 1
  showFilter.value = false
}

const filteredBgms = computed(() => {
  const kw = search.value.trim().toLowerCase()
  const seriesSet = activeSeries.value.length > 0 ? new Set(activeSeries.value) : null
  return props.bgms.filter((b) => {
    const series = getSeries(b)
    if (seriesSet && !seriesSet.has(series.trim())) return false
    if (!kw) return true
    return (
      getTitle(b).toLowerCase().includes(kw) ||
      series.toLowerCase().includes(kw) ||
      String(b.Id).includes(kw)
    )
  })
})

const pageCount = computed(() => Math.max(1, Math.ceil(filteredBgms.value.length / PAGE_SIZE)))
const pageItems = computed(() => filteredBgms.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))
</script>

<template>
  <div class="box">
    <h3 class="col-stand fw-b"><p>{{ t('dialogtitle_singlebgm') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="ds-fx">
          <div class="w35 mr-s">
            <button type="button" class="btn-base popup-modal mr-s" @click="openFilter">
              {{ t('msg_filter') }}<span class="popup-icon"></span>
            </button>
          </div>
          <div class="w65 ml-s">
            <input
              v-model="search"
              type="text"
              class="input-txt"
              :placeholder="t('bgm_filter_placeholder')"
              @input="page = 1"
            />
          </div>
        </div>
      </li>

      <li v-if="filteredBgms.length === 0" class="item pa-m ta-c">无数据</li>
      <li v-for="bgm in pageItems" v-else :key="bgm.Id" class="item pa-m">
        <div class="ds-fx fx-va-c">
          <div class="w85 mx-ss">
            <div class="prompt-area">
              <p class="fz-s ellipsis">{{ getTitle(bgm) }}</p>
            </div>
            <p class="col-sub fz-ss">{{ getSeries(bgm) }}</p>
          </div>
          <div class="w15 fx-item-c">
            <button
              type="button"
              class="btn-base"
              :class="{ disabled: props.selectedBgmId === bgm.Id }"
              :disabled="props.selectedBgmId === bgm.Id"
              @click="emit('select', bgm.Id)"
            >
              {{ t('msg_pick') }}
            </button>
          </div>
        </div>
      </li>

      <li v-if="pageCount > 1" class="item pa-m">
        <SnowPager v-model:page="page" :page-count="pageCount" />
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item">
        <a href="#" class="left-arrow" @click.prevent="emit('cancel')">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </a>
      </li>
    </ul>
  </div>

  <div v-if="showFilter" class="snow-modal-backdrop" @click="showFilter = false">
    <div class="snow-modal-panel filter-panel" @click.stop>
      <div class="box">
        <h3><p class="col-stand fw-b">{{ t('msg_filter') }}</p></h3>
        <ul>
          <li class="item pt-ll pb-m px-m">
            <div class="mb-ll series-block">
              <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">{{ t('msg_series_select') }}</h4>
              <div class="official-filter-series-grid">
                <button
                  v-for="series in availableSeries"
                  :key="series"
                  type="button"
                  class="official-filter-tile"
                  :class="{ selected: draftSeries.includes(series) }"
                  @click="toggleDraftSeries(series)"
                >
                  <img v-if="seriesLogoMap.get(series)" :src="seriesLogoMap.get(series)" :alt="series" class="ms-series-tile-logo" />
                  <span v-else>{{ series }}</span>
                </button>
              </div>
            </div>

            <div class="mb-m">
              <input
                v-model="draftKeyword"
                type="text"
                class="input-txt"
                :placeholder="t('bgm_filter_placeholder')"
              />
            </div>

            <div class="pr-s mb-m">
              <button type="button" class="btn-base thin" @click="toggleSelectAllFilter">
                {{ hasAnyDraftFilter ? t('msg_filter_clear') : t('msg_filter_all') }}
              </button>
            </div>

            <div class="magic-box ds-fx fx-va-c pa-m">
              <button type="button" class="btn-base mr-s" @click="applyFilter">{{ t('msg_ok') }}</button>
              <button type="button" class="btn-base denial ml-s" @click="showFilter = false">{{ t('msg_cancel') }}</button>
            </div>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
