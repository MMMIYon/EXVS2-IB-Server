import { defineStore } from 'pinia'
import { ref } from 'vue'
import { http } from '@/api/http'

/**
 * 对应 WebUIInfinite/Client/wwwroot/data/ 下的 31 份静态目录 JSON。
 * 采用按需加载 + 内存缓存，避免 Blazor 原版启动时串行阻塞加载全部 14 个服务。
 */
export const CATALOG_PATHS = {
  bgms: '/data/Bgms.json',
  gamepadOptions: '/data/GamepadOptions.json',
  gauges: '/data/Gauges.json',
  mobileSuits: '/data/MobileSuits.json',
  msFighting: '/data/ms_fighting.json',
  msFightingZh: '/data/ms_fighting_zh.json',
  navigators: '/data/Navigators.json',
  stages: '/data/Stages.json',
  customizeComment: '/data/comment/CustomizeComment.json',
  customizeCommentPhrase: '/data/comment/CustomizeCommentPhrase.json',
  displayOptions: '/data/display/DisplayOptions.json',
  lockOnMarkers: '/data/lock_on_markers/lock_on_markers.json',
  mobileSuitFamiliarity: '/data/mastery/MobileSuitFamiliarity.json',
  naviFamiliarity: '/data/mastery/NaviFamiliarity.json',
  messageTemplates: '/data/messages/MessageTemplates.json',
  stamps: '/data/messages/Stamps.json',
  stickerBackgrounds: '/data/sticker/Backgrounds.json',
  stickerEffects: '/data/sticker/Effects.json',
  stickerTrackerTypes: '/data/sticker/TrackerTypes.json',
  teamBackgrounds: '/data/team/Backgrounds.json',
  teamEffects: '/data/team/Effects.json',
  teamEmblems: '/data/team/Emblems.json',
  teamMastery: '/data/team/Mastery.json',
  teamNameFontColors: '/data/team/NameFontColors.json',
  titleBackgrounds: '/data/titles/Backgrounds.json',
  titleEffects: '/data/titles/Effects.json',
  titleOrnaments: '/data/titles/Ornaments.json',
  titles: '/data/titles/Titles.json',
  triadSkills: '/data/triad/TriadSkills.json',
  triadStages: '/data/triad/TriadStages.json',
  triadTeamBanners: '/data/triad/TriadTeamBanners.json',
} as const

export type CatalogKey = keyof typeof CATALOG_PATHS

export const useCatalogStore = defineStore('catalog', () => {
  const cache = ref<Partial<Record<CatalogKey, unknown>>>({})
  const inflight = new Map<CatalogKey, Promise<unknown>>()

  async function load<T = unknown>(key: CatalogKey): Promise<T> {
    if (cache.value[key] !== undefined) {
      return cache.value[key] as T
    }

    const existing = inflight.get(key)
    if (existing) {
      return existing as Promise<T>
    }

    const promise = http
      .get<T>(CATALOG_PATHS[key])
      .then((data) => {
        cache.value[key] = data
        return data
      })
      .finally(() => {
        inflight.delete(key)
      })

    inflight.set(key, promise)
    return promise
  }

  async function loadMany(keys: CatalogKey[]): Promise<void> {
    await Promise.all(keys.map((key) => load(key)))
  }

  return {
    cache,
    load,
    loadMany,
  }
})
