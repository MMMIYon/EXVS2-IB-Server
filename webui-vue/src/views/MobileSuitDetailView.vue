<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { useCatalogStore } from '@/stores/catalog'
import { getCostClass, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitCatalogFull extends LocalizedCatalogItem {
  Pilot?: string
  PilotJP?: string
  PilotCN?: string
  PilotTC?: string
  PilotTC2?: string
}

interface MsFightingWeapon {
  slot: string
  name: string
  cmdIcons: string[]
}

interface MsFightingFormation {
  name: string
  weapons: MsFightingWeapon[]
}

interface MsFightingSuit {
  slug: string
  msId: number
  seriesId: number
  cost: number
  nameJp: string
  pilotJp: string
  msImage: string
  modelNumber: string
  height: string
  weight: string
  affiliation: string
  formations: MsFightingFormation[]
}

interface MsFightingCatalog {
  series: Array<{ seriesId: number; logo: string }>
  suits: MsFightingSuit[]
}

interface MsFightingLocalization {
  slots?: Record<string, string>
  affiliations?: Record<string, string>
  formations?: Record<string, string>
  weapons?: Record<string, string>
}

const { t, locale } = useI18n()
const route = useRoute()
const catalog = useCatalogStore()

const slug = computed(() => String(route.params.slug || ''))
const loading = ref(true)
const suit = ref<MsFightingSuit | null>(null)
const seriesLogo = ref('')
const formIndex = ref(0)
const pilotFallback = ref(false)
const mobileSuits = ref<MobileSuitCatalogFull[]>([])
const zhMap = ref<MsFightingLocalization>({})

const useZh = computed(() => !locale.value.toLowerCase().startsWith('ja'))

const currentFormation = computed(() => {
  const forms = suit.value?.formations || []
  if (forms.length === 0) return null
  return forms[Math.min(Math.max(formIndex.value, 0), forms.length - 1)]
})

const pilotImagePath = computed(() => {
  if (pilotFallback.value || !suit.value?.msId) return '/images/character/pilots/0_0.webp'
  return `/images/character/pilots/${suit.value.msId}_0.webp`
})

function assetUrl(path?: string): string {
  if (!path) return ''
  if (path.startsWith('http://') || path.startsWith('https://') || path.startsWith('/')) return path
  return `/${path}`
}

function displayName(s: MsFightingSuit): string {
  if (s.msId > 0) {
    const item = mobileSuits.value.find((m) => m.Id === s.msId)
    const local = pickLocalizedValue(item, locale.value)
    if (local && local !== '-' && local !== '?') return local
  }
  return s.nameJp
}

function displayPilot(s: MsFightingSuit): string {
  const item = s.msId > 0 ? mobileSuits.value.find((m) => m.Id === s.msId) : undefined
  if (item) {
    const picked =
      locale.value === 'ja'
        ? item.PilotJP
        : locale.value === 'zh-Hans'
          ? item.PilotCN
          : locale.value === 'zh-Hant'
            ? item.PilotTC
            : locale.value === 'zh-Hant-TW'
              ? item.PilotTC2
              : item.Pilot
    if (picked && picked !== '-' && picked !== '?') return picked
  }
  return s.pilotJp
}

function tr(dict: Record<string, string> | undefined, key: string): string {
  if (useZh.value && dict && dict[key]) return dict[key]
  return key
}

function prevFormation() {
  const len = suit.value?.formations?.length || 0
  if (len <= 1) return
  formIndex.value = (formIndex.value - 1 + len) % len
}

function nextFormation() {
  const len = suit.value?.formations?.length || 0
  if (len <= 1) return
  formIndex.value = (formIndex.value + 1) % len
}

async function load() {
  loading.value = true
  formIndex.value = 0
  pilotFallback.value = false
  try {
    const [msCat, fightCat, fightZh] = await Promise.all([
      catalog.load<MobileSuitCatalogFull[]>('mobileSuits').catch(() => []),
      catalog.load<MsFightingCatalog>('msFighting').catch(() => ({ series: [], suits: [] })),
      catalog.load<MsFightingLocalization>('msFightingZh').catch(() => ({})),
    ])

    mobileSuits.value = msCat || []
    zhMap.value = fightZh || {}

    const targetSlug = slug.value.toLowerCase()
    const numId = Number(slug.value)
    const found =
      (fightCat?.suits || []).find(
        (s) => s.slug.toLowerCase() === targetSlug || (Number.isInteger(numId) && numId > 0 && s.msId === numId),
      ) || null

    suit.value = found
    if (found) {
      const ser = (fightCat?.series || []).find((x) => x.seriesId === found.seriesId)
      seriesLogo.value = assetUrl(ser?.logo)
    } else {
      seriesLogo.value = ''
    }
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch(slug, load)
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 ms-type"></span>{{ t('s_ms_fighting') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p class="col-stand fw-b">{{ t('s_ms_fighting') }}</p></h3>
    <ul><li class="item pa-m">Loading...</li></ul>
  </div>

  <div v-else-if="!suit" class="box">
    <h3><p class="col-stand fw-b">{{ t('s_ms_fighting') }}</p></h3>
    <ul><li class="item pa-m ta-c">未找到该机体详情。</li></ul>
  </div>

  <div v-else class="box">
    <h3>
      <p class="fz-ss fw-b">{{ displayName(suit) }}</p>
    </h3>
    <ul>
      <li class="item pa-m" style="overflow: hidden">
        <div class="detail-par-ms-wrap">
          <div v-if="suit.msImage" class="detail-ms-img">
            <img :src="assetUrl(suit.msImage)" :alt="displayName(suit)" />
          </div>
          <div class="detail-cost-img pl-m">
            <span class="ds-ib va-m" :class="getCostClass(suit.cost)"></span>
          </div>
          <div v-if="seriesLogo" class="detail-ser-title-img">
            <img :src="seriesLogo" alt="" />
          </div>
          <div class="detail-par-img">
            <img :src="pilotImagePath" :alt="displayPilot(suit)" data-hide-on-error="false" @error="pilotFallback = true" />
            <p class="prompt-area mt-ss pa-ss fz-ss ta-c ellipsis">{{ displayPilot(suit) }}</p>
          </div>
          <div class="detail-text">
            <div class="ds-fx">
              <div class="w50">
                <table class="ms_fighting fz-xs">
                  <tbody>
                    <tr><th class="w40">{{ useZh ? '型号' : '形式型番' }}</th><td class="w60">{{ suit.modelNumber }}</td></tr>
                    <tr><th class="w40">全高</th><td class="w60">{{ suit.height }}</td></tr>
                  </tbody>
                </table>
              </div>
              <div class="w50">
                <table class="ms_fighting fz-xs">
                  <tbody>
                    <tr><th class="w40">重量</th><td class="w60">{{ suit.weight }}</td></tr>
                    <tr><th class="w40">所属</th><td class="w60">{{ tr(zhMap.affiliations, suit.affiliation) }}</td></tr>
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      </li>

      <template v-if="suit.formations?.length">
        <li class="item pa-m">
          <div class="ms-form-switcher">
            <button v-if="suit.formations.length > 1" type="button" class="btn-base ms-form-nav" @click="prevFormation">&lt;</button>
            <p class="ms-form-title fz-s fw-b col-stand ta-c">{{ tr(zhMap.formations, currentFormation?.name || '') }}</p>
            <button v-if="suit.formations.length > 1" type="button" class="btn-base ms-form-nav" @click="nextFormation">&gt;</button>
          </div>
          <div v-if="suit.formations.length > 1" class="ms-form-dots mt-ss">
            <button
              v-for="(_, idx) in suit.formations"
              :key="idx"
              type="button"
              class="ms-form-dot"
              :class="{ active: idx === formIndex }"
              @click="formIndex = idx"
            ></button>
          </div>
        </li>

        <li v-for="(weapon, wi) in currentFormation?.weapons || []" :key="wi" class="item pa-m">
          <div class="fz-s">
            <p class="col-light">{{ tr(zhMap.slots, weapon.slot) }}</p>
            <div class="mb-ss pl-m mt-ss">
              <div class="prompt-area ms-weapon-bar">
                <p class="ms-weapon-name">{{ tr(zhMap.weapons, weapon.name) }}</p>
                <div v-if="weapon.cmdIcons?.length" class="ms-weapon-icons">
                  <img v-for="(icon, ii) in weapon.cmdIcons" :key="ii" :src="assetUrl(icon)" alt="" />
                </div>
              </div>
            </div>
          </div>
        </li>
      </template>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/MobileSuits" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
