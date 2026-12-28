<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull, PlayerLevelProfileFull, StickerDto } from '@/api/customize'
import { portalApi } from '@/api/portal'
import type { CardBattleSummaryFull } from '@/api/records'
import SnowPager from '@/components/SnowPager.vue'
import StickerPreview from './StickerPreview.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import { useToastStore } from '@/stores/toast'
import { getMasteryClass, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitWithPoses extends LocalizedCatalogItem {
  Poses?: LocalizedCatalogItem[]
  Costumes?: LocalizedCatalogItem[]
}

interface RawOption {
  Id?: number
  ID?: number
  Value?: string
  ValueJP?: string
  ValueCN?: string
  ValueTC?: string
  ValueTC2?: string
}

const props = withDefaults(
  defineProps<{
    chipId?: string
    sticker: StickerDto
    isCommon?: boolean
    mobileSuitId?: number
    profile: BasicProfileFull
    playerLevel: PlayerLevelProfileFull
    summary?: CardBattleSummaryFull | null
    saving?: boolean
  }>(),
  {
    chipId: '',
    isCommon: false,
    mobileSuitId: 0,
    summary: null,
  },
)

const emit = defineEmits<{
  save: []
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const auth = useAuthStore()
const catalog = useCatalogStore()
const toast = useToastStore()

type StickerTab = 'machine' | 'pilot' | 'effect' | 'background' | 'subBackground' | 'tracker'

const PAGE_SIZE = 10

const activeTab = ref<StickerTab>(props.isCommon ? 'effect' : 'machine')
const search = ref('')
const page = ref(1)
const fullscreen = ref(false)
const snapshot = ref('')

const hiddenBgIds = ref<number[]>([])
const hiddenEffectIds = ref<number[]>([])
const archiveSaving = ref(false)
const showArchivedView = ref(false)
const archivedSearch = ref('')
const archivedPage = ref(1)

const mobileSuits = ref<MobileSuitWithPoses[]>([])
const backgrounds = ref<RawOption[]>([])
const effects = ref<RawOption[]>([])
const trackerTypes = ref<RawOption[]>([])

const isMachinePartEnabled = computed(() => !props.isCommon && props.mobileSuitId > 0)
const layoutIndex = computed({
  get: () => props.sticker.basePanelId ?? 0,
  set: (val: number) => {
    const clamped = Math.min(2, Math.max(0, val))
    props.sticker.basePanelId = clamped
    // 布局 C = Ex（觉醒特写）
    props.sticker.cutinImageUseFlag = clamped === 2
    props.sticker.pilotImageDispFlag = clamped !== 0
    if (!isTabAllowed(activeTab.value)) {
      activeTab.value = 'effect'
    }
  },
})

const isPilotEnabled = computed(() => isMachinePartEnabled.value && layoutIndex.value !== 0)
const isSubBackgroundEnabled = computed(() => layoutIndex.value !== 0)

function isTabAllowed(tab: StickerTab): boolean {
  if (tab === 'machine') return isMachinePartEnabled.value
  if (tab === 'pilot') return isPilotEnabled.value
  if (tab === 'subBackground') return isSubBackgroundEnabled.value
  return true
}

function setTab(tab: StickerTab) {
  if (!isTabAllowed(tab)) return
  activeTab.value = tab
  search.value = ''
  page.value = 1
}

const currentMs = computed(() => mobileSuits.value.find((m) => m.Id === props.mobileSuitId))
const mobileSuitName = computed(() =>
  props.mobileSuitId > 0 ? pickLocalizedValue(currentMs.value, locale.value) || `MS ${props.mobileSuitId}` : '',
)

const masteryClass = computed(() => {
  if (!props.mobileSuitId) return 'blue0'
  const pts = props.summary?.mobileSuits?.find((x) => x.mstMobileSuitId === props.mobileSuitId)?.masteryPoint ?? 0
  return getMasteryClass(pts)
})

function optionId(item: RawOption): number {
  return item.Id ?? item.ID ?? 0
}

function optionLabel(item: RawOption): string {
  return pickLocalizedValue({ ...item, Id: optionId(item) }, locale.value) || `#${optionId(item)}`
}

const rawOptions = computed<RawOption[]>(() => {
  if (activeTab.value === 'machine') {
    const list: RawOption[] = [...(currentMs.value?.Poses || [])]
    if (!list.some((x) => optionId(x) === 0)) {
      list.unshift({ Id: 0, Value: t('sticker_pool_default') })
    }
    return list
  }
  if (activeTab.value === 'pilot') {
    const list: RawOption[] = [...(currentMs.value?.Costumes || [])]
    if (!list.some((x) => optionId(x) === 0)) {
      list.unshift({ Id: 0, Value: t('sticker_pool_default') })
    }
    return list
  }
  if (activeTab.value === 'effect') return effects.value
  return backgrounds.value
})

const isArchivableTab = computed(
  () => activeTab.value === 'background' || activeTab.value === 'subBackground' || activeTab.value === 'effect',
)
const archiveKind = computed<'background' | 'effect'>(() =>
  activeTab.value === 'effect' ? 'effect' : 'background',
)
const currentHiddenIds = computed(() =>
  archiveKind.value === 'effect' ? hiddenEffectIds.value : hiddenBgIds.value,
)
const currentHiddenSet = computed(() => new Set(currentHiddenIds.value))

const filteredOptions = computed(() => {
  const kw = search.value.trim().toLowerCase()
  const hidden = isArchivableTab.value ? currentHiddenSet.value : null
  return rawOptions.value.filter((x) => {
    const id = optionId(x)
    if (hidden && id > 0 && hidden.has(id)) return false
    if (!kw) return true
    return optionLabel(x).toLowerCase().includes(kw) || String(id).includes(kw)
  })
})

const pageCount = computed(() => Math.max(1, Math.ceil(filteredOptions.value.length / PAGE_SIZE)))
const pageOptions = computed(() => filteredOptions.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

const archivedOptions = computed(() => {
  if (!isArchivableTab.value) return []
  const hidden = currentHiddenSet.value
  return rawOptions.value.filter((x) => {
    const id = optionId(x)
    return id > 0 && hidden.has(id)
  })
})

const filteredArchivedOptions = computed(() => {
  const kw = archivedSearch.value.trim().toLowerCase()
  if (!kw) return archivedOptions.value
  return archivedOptions.value.filter(
    (x) => optionLabel(x).toLowerCase().includes(kw) || String(optionId(x)).includes(kw),
  )
})

const archivedPageCount = computed(() => Math.max(1, Math.ceil(filteredArchivedOptions.value.length / PAGE_SIZE)))
const archivedPageOptions = computed(() =>
  filteredArchivedOptions.value.slice((archivedPage.value - 1) * PAGE_SIZE, archivedPage.value * PAGE_SIZE),
)

function openArchivedView() {
  if (!isArchivableTab.value) return
  archivedSearch.value = ''
  archivedPage.value = 1
  showArchivedView.value = true
  emit('subViewChanged', true)
  window.scrollTo({ top: 0, behavior: 'auto' })
}

function closeArchivedView() {
  showArchivedView.value = false
  emit('subViewChanged', false)
  window.scrollTo({ top: 0, behavior: 'auto' })
}

async function persistArchive(kind: 'background' | 'effect', nextIds: number[], prevIds: number[]) {
  if (!auth.accessCode || !props.chipId) return
  archiveSaving.value = true
  try {
    const res = await portalApi.saveStickerArchive(auth.accessCode, props.chipId, kind, nextIds)
    if (!res?.success) {
      if (kind === 'effect') hiddenEffectIds.value = prevIds
      else hiddenBgIds.value = prevIds
      toast.error(res?.message || t('sticker_archive_save_failed'))
    }
  } catch (e) {
    if (kind === 'effect') hiddenEffectIds.value = prevIds
    else hiddenBgIds.value = prevIds
    toast.error(e instanceof Error ? e.message : t('sticker_archive_save_failed'))
  } finally {
    archiveSaving.value = false
  }
}

async function archiveItem(id: number) {
  if (!isArchivableTab.value || id <= 0 || archiveSaving.value) return
  const kind = archiveKind.value
  const prev = [...currentHiddenIds.value]
  if (prev.includes(id)) return
  const next = [...prev, id].sort((a, b) => a - b)
  if (kind === 'effect') hiddenEffectIds.value = next
  else hiddenBgIds.value = next
  if (page.value > pageCount.value) page.value = pageCount.value
  await persistArchive(kind, next, prev)
}

async function unarchiveItem(id: number) {
  if (!isArchivableTab.value || id <= 0 || archiveSaving.value) return
  const kind = archiveKind.value
  const prev = [...currentHiddenIds.value]
  if (!prev.includes(id)) return
  const next = prev.filter((x) => x !== id)
  if (kind === 'effect') hiddenEffectIds.value = next
  else hiddenBgIds.value = next
  if (archivedPage.value > archivedPageCount.value) archivedPage.value = archivedPageCount.value
  await persistArchive(kind, next, prev)
}

const currentOptionId = computed(() => {
  switch (activeTab.value) {
    case 'machine':
      return props.sticker.poseIds?.[0] ?? props.sticker.poseId ?? 0
    case 'pilot':
      return props.sticker.costumeIds?.[0] ?? 0
    case 'effect':
      return props.sticker.stickerEffectId ?? 0
    case 'subBackground':
      return props.sticker.subBackgroundId ?? 0
    default:
      return props.sticker.stickerBackgroundId ?? 0
  }
})

function optionImagePath(id: number): string {
  if (activeTab.value === 'machine') return `/images/sticker/poses/${props.mobileSuitId}_${id}.webp`
  if (activeTab.value === 'pilot') {
    const dir = layoutIndex.value === 2 ? '/images/character/pilots/cut_in' : '/images/character/pilots'
    return `${dir}/${props.mobileSuitId}_${id}.webp`
  }
  if (activeTab.value === 'effect') {
    return id === 0 ? '/images/sticker/background/0.webp' : `/images/sticker/effect/display/${id}.webp`
  }
  return `/images/sticker/background/${id}.webp`
}

function onOptionImgError(e: Event, id: number) {
  const img = e.target as HTMLImageElement | null
  if (!img || img.dataset.fallbackApplied) return
  img.dataset.fallbackApplied = '1'
  if (activeTab.value === 'machine') {
    img.src = `/images/sticker/ms/${props.mobileSuitId}_${id}.webp`
  } else {
    img.style.opacity = '0.3'
  }
}

function applyOption(id: number) {
  switch (activeTab.value) {
    case 'machine':
      props.sticker.poseId = id
      props.sticker.poseIds = [id]
      break
    case 'pilot':
      props.sticker.costumeIds = [id]
      props.sticker.pilotImageDispFlag = true
      break
    case 'effect':
      props.sticker.stickerEffectId = id
      break
    case 'subBackground':
      props.sticker.subBackgroundId = id
      break
    case 'background':
      props.sticker.stickerBackgroundId = id
      break
  }
}

function getTracker(slot: number): number {
  if (slot === 0) return props.sticker.tracker1 ?? 0
  if (slot === 1) return props.sticker.tracker2 ?? 0
  return props.sticker.tracker3 ?? 0
}

function setTracker(slot: number, val: number) {
  if (slot === 0) props.sticker.tracker1 = val
  else if (slot === 1) props.sticker.tracker2 = val
  else props.sticker.tracker3 = val
}

function revertChanges() {
  if (!snapshot.value) return
  Object.assign(props.sticker, JSON.parse(snapshot.value))
}

function resetSticker() {
  props.sticker.stickerBackgroundId = 0
  props.sticker.subBackgroundId = 0
  props.sticker.stickerEffectId = 0
  props.sticker.basePanelId = 0
  props.sticker.pilotImageDispFlag = false
  props.sticker.cutinImageUseFlag = false
  props.sticker.poseId = 0
  props.sticker.poseIds = [0]
  props.sticker.costumeIds = [0]
  props.sticker.tracker1 = 0
  props.sticker.tracker2 = 0
  props.sticker.tracker3 = 0
}

onMounted(async () => {
  snapshot.value = JSON.stringify(props.sticker)
  const [msCat, bgCat, efCat, trCat, privacyRes] = await Promise.all([
    catalog.load<MobileSuitWithPoses[]>('mobileSuits').catch(() => []),
    catalog.load<RawOption[]>('stickerBackgrounds').catch(() => []),
    catalog.load<RawOption[]>('stickerEffects').catch(() => []),
    catalog.load<RawOption[]>('stickerTrackerTypes').catch(() => []),
    auth.accessCode && props.chipId
      ? portalApi.getPrivacy(auth.accessCode, props.chipId).catch(() => null)
      : Promise.resolve(null),
  ])
  mobileSuits.value = msCat || []
  backgrounds.value = [...(bgCat || [])].sort((a, b) => optionId(a) - optionId(b))
  effects.value = [...(efCat || [])].sort((a, b) => optionId(a) - optionId(b))
  trackerTypes.value = [...(trCat || [])].sort((a, b) => optionId(a) - optionId(b))
  hiddenBgIds.value = [...(privacyRes?.data?.hiddenStickerBackgrounds || [])]
  hiddenEffectIds.value = [...(privacyRes?.data?.hiddenStickerEffects || [])]
})

onUnmounted(() => {
  if (showArchivedView.value) {
    emit('subViewChanged', false)
  }
})
</script>

<template>
  <template v-if="!showArchivedView">
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('s_player_sticker') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <StickerPreview
          :sticker="props.sticker"
          :mobile-suit-id="props.mobileSuitId"
          :is-machine-part="isMachinePartEnabled"
          :player-name="props.profile.userName || ''"
          :mobile-suit-name="mobileSuitName"
          :mastery-class="masteryClass"
          :player-level="props.playerLevel.playerLevel"
          :badge-id="props.playerLevel.badgeId"
          :summary="props.summary"
          :default-title="props.profile.defaultTitle"
          :sub-title1="props.profile.subTitle1"
          :sub-title2="props.profile.subTitle2"
        />
      </li>

      <li class="item pa-m ds-fx">
        <div class="w50 pr-s">
          <button type="button" class="btn-base w100" :disabled="props.saving" @click="emit('save')">
            {{ t('s_save') }}
          </button>
        </div>
        <div class="w50 pl-s">
          <button type="button" class="btn-base w100" @click="fullscreen = true">
            {{ t('sticker_fullscreen') }}
          </button>
        </div>
      </li>

      <li class="item pa-m ds-fx">
        <div class="w50 pr-s">
          <button type="button" class="btn-base denial w100" @click="revertChanges">{{ t('msg_revert') }}</button>
        </div>
        <div class="w50 pl-s">
          <button type="button" class="btn-base denial w100" @click="resetSticker">{{ t('msg_reset') }}</button>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">{{ t('sticker_layout') }}</h4>
        <div class="select-box">
          <select v-model.number="layoutIndex">
            <option class="select-option" :value="0">{{ t('sticker_layout_a') }}</option>
            <option class="select-option" :value="1">{{ t('sticker_layout_b') }}</option>
            <option class="select-option" :value="2">{{ t('sticker_layout_c') }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <div class="segment-box fz-ss sticker-tabs">
          <label :class="{ active: activeTab === 'machine', disabled: !isMachinePartEnabled }" @click="setTab('machine')">
            <span class="label">{{ t('sticker_tab_machine') }}</span>
          </label>
          <label :class="{ active: activeTab === 'pilot', disabled: !isPilotEnabled }" @click="setTab('pilot')">
            <span class="label">{{ t('sticker_tab_pilot') }}</span>
          </label>
          <label :class="{ active: activeTab === 'effect' }" @click="setTab('effect')">
            <span class="label">{{ t('sticker_tab_effect') }}</span>
          </label>
          <label :class="{ active: activeTab === 'background' }" @click="setTab('background')">
            <span class="label">{{ t('sticker_tab_background') }}</span>
          </label>
          <label :class="{ active: activeTab === 'subBackground', disabled: !isSubBackgroundEnabled }" @click="setTab('subBackground')">
            <span class="label">{{ t('sticker_tab_sub_background') }}</span>
          </label>
          <label :class="{ active: activeTab === 'tracker' }" @click="setTab('tracker')">
            <span class="label">{{ t('sticker_tab_tracker') }}</span>
          </label>
        </div>
      </li>

      <template v-if="activeTab === 'tracker'">
        <li v-for="slot in [0, 1, 2]" :key="slot" class="item pa-m">
          <div class="official-row">
            <span class="official-label">{{ t(`tracker_${slot + 1}`) }}</span>
            <div class="select-box">
              <select
                :value="getTracker(slot)"
                @change="(e) => setTracker(slot, Number((e.target as HTMLSelectElement).value))"
              >
                <option v-for="item in trackerTypes" :key="optionId(item)" :value="optionId(item)">
                  {{ optionLabel(item) }}
                </option>
              </select>
            </div>
          </div>
        </li>
      </template>

      <template v-else>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c sticker-search-row">
            <input
              v-model="search"
              type="text"
              class="input-txt sticker-search-input"
              :placeholder="t('ui_search_placeholder')"
              @input="page = 1"
            />
            <button
              v-if="isArchivableTab"
              type="button"
              class="btn-base sticker-archived-btn ml-ss"
              @click="openArchivedView"
            >
              {{ t('sticker_archived_btn') }} ({{ archivedOptions.length }})
            </button>
          </div>
        </li>

        <li v-for="opt in pageOptions" :key="optionId(opt)" class="item pa-m">
          <div v-if="currentOptionId === optionId(opt)" class="ds-fx fx-hz-s pb-s">
            <span class="status-badge fz-xs w20">{{ t('marker_selected') }}</span>
          </div>
          <div class="prompt-area pa-ss mb-m">
            <div class="ta-l fz-s ellipsis">{{ optionLabel(opt) }}</div>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w75 prompt-area">
              <div class="sticker-wrap">
                <img
                  class="sticker-wrap-img"
                  :src="optionImagePath(optionId(opt))"
                  alt=""
                  loading="lazy"
                  data-hide-on-error="false"
                  @error="(e) => onOptionImgError(e, optionId(opt))"
                />
              </div>
            </div>
            <div class="w20 fz-ss ml-ss sticker-item-actions">
              <button type="button" class="btn-base w100" @click="applyOption(optionId(opt))">{{ t('msg_pick') }}</button>
              <button
                v-if="isArchivableTab && optionId(opt) > 0"
                type="button"
                class="btn-base denial w100 mt-s"
                :disabled="archiveSaving"
                @click="archiveItem(optionId(opt))"
              >
                {{ t('sticker_archive_action') }}
              </button>
            </div>
          </div>
        </li>

        <li v-if="pageCount > 1" class="item pa-m">
          <SnowPager v-model:page="page" :page-count="pageCount" />
        </li>
      </template>
    </ul>
  </div>
  </template>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">
          {{ t('sticker_archived_btn') }} - {{ archiveKind === 'effect' ? t('sticker_tab_effect') : t('sticker_tab_background') }}
        </p>
      </h3>
      <ul>
        <li class="item pa-m">
          <input
            v-model="archivedSearch"
            type="text"
            class="input-txt"
            :placeholder="t('ui_search_placeholder')"
            @input="archivedPage = 1"
          />
        </li>

        <li v-if="filteredArchivedOptions.length === 0" class="item pa-m ta-c col-stand fz-s">
          {{ t('sticker_archived_empty') }}
        </li>

        <li v-for="opt in archivedPageOptions" :key="optionId(opt)" class="item pa-m">
          <div v-if="currentOptionId === optionId(opt)" class="ds-fx fx-hz-s pb-s">
            <span class="status-badge fz-xs w20">{{ t('marker_selected') }}</span>
          </div>
          <div class="prompt-area pa-ss mb-m">
            <div class="ta-l fz-s ellipsis">{{ optionLabel(opt) }}</div>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w75 prompt-area">
              <div class="sticker-wrap">
                <img
                  class="sticker-wrap-img"
                  :src="optionImagePath(optionId(opt))"
                  alt=""
                  loading="lazy"
                  data-hide-on-error="false"
                  @error="(e) => onOptionImgError(e, optionId(opt))"
                />
              </div>
            </div>
            <div class="w20 fz-ss ml-ss sticker-item-actions">
              <button type="button" class="btn-base w100" @click="applyOption(optionId(opt))">{{ t('msg_pick') }}</button>
              <button
                type="button"
                class="btn-base denial w100 mt-s"
                :disabled="archiveSaving"
                @click="unarchiveItem(optionId(opt))"
              >
                {{ t('sticker_unarchive_action') }}
              </button>
            </div>
          </div>
        </li>

        <li v-if="archivedPageCount > 1" class="item pa-m">
          <SnowPager v-model:page="archivedPage" :page-count="archivedPageCount" />
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="closeArchivedView">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <div v-if="fullscreen" class="sticker-zoom-overlay" @click="fullscreen = false">
    <div class="sticker-zoom-panel" @click.stop>
      <StickerPreview
        :sticker="props.sticker"
        :mobile-suit-id="props.mobileSuitId"
        :is-machine-part="isMachinePartEnabled"
        :large="true"
        :player-name="props.profile.userName || ''"
        :mobile-suit-name="mobileSuitName"
        :mastery-class="masteryClass"
        :player-level="props.playerLevel.playerLevel"
        :badge-id="props.playerLevel.badgeId"
        :summary="props.summary"
        :default-title="props.profile.defaultTitle"
        :sub-title1="props.profile.subTitle1"
        :sub-title2="props.profile.subTitle2"
      />
    </div>
  </div>
</template>

<style scoped>
.sticker-search-row {
  gap: 8px;
}

.sticker-search-input {
  flex: 1 1 auto;
  min-width: 0;
}

.sticker-archived-btn {
  flex: 0 0 auto;
  width: auto;
  white-space: nowrap;
  padding-left: 12px;
  padding-right: 12px;
}

.sticker-item-actions {
  display: flex;
  flex-direction: column;
}
</style>
