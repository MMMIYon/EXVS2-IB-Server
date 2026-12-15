<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { StickerDto } from '@/api/customize'
import type { CardBattleSummaryFull } from '@/api/records'
import type { TitleDto } from '@/api/types'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface TrackerTypeItem extends LocalizedCatalogItem {
  ID?: number
  Type?: number
}

const props = withDefaults(
  defineProps<{
    sticker: StickerDto
    mobileSuitId?: number
    isMachinePart?: boolean
    large?: boolean
    playerName?: string
    mobileSuitName?: string
    masteryClass?: string
    playerLevel?: number
    badgeId?: number
    summary?: CardBattleSummaryFull | null
    defaultTitle?: TitleDto | null
    subTitle1?: TitleDto | null
    subTitle2?: TitleDto | null
  }>(),
  {
    mobileSuitId: 0,
    isMachinePart: false,
    large: false,
    playerName: '',
    mobileSuitName: '',
    masteryClass: 'blue0',
    playerLevel: 0,
    badgeId: 0,
    summary: null,
    defaultTitle: null,
    subTitle1: null,
    subTitle2: null,
  },
)

const { locale } = useI18n()
const catalog = useCatalogStore()
const trackerTypes = ref<TrackerTypeItem[]>([])

const layoutIndex = computed(() => Math.min(2, Math.max(0, props.sticker.basePanelId ?? 0)))
const layoutClass = computed(() => `layout-${['a', 'b', 'c'][layoutIndex.value]}`)

const backgroundPath = computed(() => `/images/sticker/background/${props.sticker.stickerBackgroundId ?? 0}.webp`)
const subBackgroundPath = computed(() => `/images/sticker/background/${props.sticker.subBackgroundId ?? 0}.webp`)
const effectDisplayPath = computed(() => `/images/sticker/effect/display/${props.sticker.stickerEffectId ?? 0}.webp`)

const borderPath = computed(() => {
  if (layoutIndex.value === 1) return '/images/sticker/border/sticker_border2.png'
  if (layoutIndex.value === 2) return '/images/sticker/border/sticker_border3.png'
  return '/images/sticker/border/sticker_border1.png'
})

const currentPoseId = computed(() => props.sticker.poseIds?.[0] ?? props.sticker.poseId ?? 0)
const posePath = computed(() => `/images/sticker/poses/${props.mobileSuitId}_${currentPoseId.value}.webp`)
const poseFallbackPath = computed(() => `/images/sticker/ms/${props.mobileSuitId}_${currentPoseId.value}.webp`)

const currentCostumeId = computed(() => props.sticker.costumeIds?.[0] ?? 0)
const pilotDir = computed(() => (layoutIndex.value === 2 ? '/images/character/pilots/cut_in' : '/images/character/pilots'))
const pilotPath = computed(() => `${pilotDir.value}/${props.mobileSuitId}_${currentCostumeId.value}.webp`)
const pilotFallbackPath = computed(() => `${pilotDir.value}/${props.mobileSuitId}_0.webp`)

const levelPlatePath = computed(() => `/images/player/level/${Math.min(props.playerLevel, 1000)}.webp`)

const trackerIds = computed(() =>
  [props.sticker.tracker1, props.sticker.tracker2, props.sticker.tracker3].filter((id) => (id ?? 0) > 0),
)

function findTrackerType(id: number): TrackerTypeItem | undefined {
  return trackerTypes.value.find((t) => (t.Id ?? t.ID) === id)
}

function trackerKind(id: number): 'title' | 'level' | 'class' | 'stat' {
  const type = findTrackerType(id)?.Type
  if (type === 9) return 'title'
  if (type === 4) return 'level'
  if (type === 5 || type === 6) return 'class'
  return 'stat'
}

function titleForTracker(id: number): TitleDto | null | undefined {
  if (id === 101) return props.subTitle1
  if (id === 102) return props.subTitle2
  return props.defaultTitle
}

function trackerName(id: number): string {
  const item = findTrackerType(id)
  if (!item) return ''
  let name = pickLocalizedValue(item, locale.value)
  if (name.startsWith('[')) {
    const end = name.indexOf(']')
    if (end > 0) name = name.slice(end + 1).trim()
  }
  return name
}

function trackerValue(id: number): string {
  const sum = props.summary
  if (!sum) return ''
  const ms = sum.mobileSuits?.find((x) => x.mstMobileSuitId === props.mobileSuitId)
  const stat = sum.statistics

  switch (id) {
    case 1:
    case 20:
      return (sum.total?.battleCount ?? 0).toLocaleString()
    case 2:
      return (sum.total?.winCount ?? 0).toLocaleString()
    case 4:
      return (stat?.enemyDefeatedCount ?? 0).toLocaleString()
    case 5:
      return (stat?.tenConsecutiveWinCount ?? 0).toLocaleString()
    case 6:
      return (stat?.noDamageBattleCount ?? 0).toLocaleString()
    case 8:
      return `${(sum.total?.winRate ?? 0).toFixed(1)}%`
    case 12:
      return (ms?.battleCount ?? 0).toLocaleString()
    case 13:
      return (ms?.winCount ?? 0).toLocaleString()
    case 14:
      return (ms?.givenDamage ?? 0).toLocaleString()
    case 15:
      return (ms?.enemyDefeatedCount ?? 0).toLocaleString()
    case 16:
      return (ms?.tenConsecutiveWinCount ?? 0).toLocaleString()
    case 17:
      return (ms?.noDamageBattleCount ?? 0).toLocaleString()
    case 18:
      return (ms?.exBurstDamage ?? 0).toLocaleString()
    case 19:
    case 25:
      return `${(ms?.winRate ?? 0).toFixed(1)}%`
    case 22:
      return `${(sum.classMatchSolo?.winRate ?? 0).toFixed(1)}%`
    default:
      return ''
  }
}

function classIconPath(id: number): string {
  const info = id === 11 ? props.summary?.teamClass : props.summary?.soloClass
  if (!info || !info.classId) return '/images/player/class/0_0.webp'
  return `/images/player/class/${info.classId}_${info.grade}.webp`
}

function onImgFallback(e: Event, fallbackSrc: string) {
  const img = e.target as HTMLImageElement | null
  if (!img || img.dataset.fallbackApplied) return
  img.dataset.fallbackApplied = '1'
  img.src = fallbackSrc
  img.style.display = ''
}

function onHideImg(e: Event) {
  const img = e.target as HTMLImageElement | null
  if (img) img.style.display = 'none'
}

onMounted(async () => {
  trackerTypes.value = (await catalog.load<TrackerTypeItem[]>('stickerTrackerTypes').catch(() => [])) || []
})
</script>

<template>
  <div
    class="player-sticker-002 sticker-preview-box"
    :class="[layoutClass, { 'has-trackers': trackerIds.length > 0, 'is-large': props.large }]"
  >
    <div class="sticker-canvas">
      <img class="sp-bg" :src="backgroundPath" alt="" />

      <div v-if="layoutIndex !== 0" class="sp-subbg-wrap">
        <img class="sp-subbg" :src="subBackgroundPath" alt="" data-hide-on-error="false" @error="onHideImg" />
      </div>

      <div v-if="props.isMachinePart" class="sp-pose-wrap">
        <img
          :key="posePath"
          class="sp-pose"
          :src="posePath"
          alt=""
          data-hide-on-error="false"
          @error="(e) => onImgFallback(e, poseFallbackPath)"
        />
      </div>

      <div v-if="props.isMachinePart && layoutIndex !== 0" class="sp-pilot-wrap">
        <img
          :key="pilotPath"
          class="sp-pilot"
          :src="pilotPath"
          alt=""
          data-hide-on-error="false"
          @error="(e) => onImgFallback(e, pilotFallbackPath)"
        />
      </div>

      <img v-if="(props.sticker.stickerEffectId ?? 0) > 0" class="sp-effect" :src="effectDisplayPath" alt="" />

      <img class="sp-frame" :src="borderPath" alt="" />

      <img class="sp-name-bg" src="/images/sticker/border/sticker_name_base.png" alt="" />
      <div class="sp-name">{{ props.playerName }}</div>

      <template v-if="props.isMachinePart">
        <img class="sp-msname-bg" src="/images/sticker/border/sticker_ms_name_base.png" alt="" />
        <div class="sp-msbar">
          <span class="mastery" :class="props.masteryClass"></span>
          <span class="sp-msname">{{ props.mobileSuitName }}</span>
        </div>
      </template>

      <div v-if="trackerIds.length > 0" class="sp-trackers">
        <div v-for="(tid, idx) in trackerIds" :key="`${tid}-${idx}`" class="sp-tracker">
          <template v-if="trackerKind(tid) === 'title'">
            <img class="sp-tracker-bg" src="/images/sticker/border/sticker_title_back.png" alt="" />
            <div class="sp-tracker-title">
              <span v-if="titleForTracker(tid)?.customText?.trim()" class="sp-tracker-title-text">
                {{ titleForTracker(tid)!.customText }}
              </span>
              <img
                v-else
                class="sp-tracker-title-img"
                :src="`/images/player/title/${titleForTracker(tid)?.textId ?? 0}.webp`"
                alt=""
              />
            </div>
          </template>

          <template v-else-if="trackerKind(tid) === 'level'">
            <img class="sp-tracker-level" :src="levelPlatePath" alt="" />
            <img v-if="props.badgeId > 0" class="sp-tracker-badge" :src="`/images/player/badge/${props.badgeId}.webp`" alt="" />
          </template>

          <template v-else-if="trackerKind(tid) === 'class'">
            <img class="sp-tracker-class" :src="classIconPath(tid)" alt="" />
          </template>

          <template v-else>
            <img class="sp-tracker-bg" src="/images/sticker/border/sticker_number_back.png" alt="" />
            <img class="sp-tracker-logo" src="/images/sticker/tracker/0.webp" alt="" />
            <div class="sp-tracker-text">
              <span class="sp-tracker-name">{{ trackerName(tid) }}</span>
              <span class="sp-tracker-value">{{ trackerValue(tid) }}</span>
            </div>
          </template>
        </div>
      </div>
    </div>
  </div>
</template>
