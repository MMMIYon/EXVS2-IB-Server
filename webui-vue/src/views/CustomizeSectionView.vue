<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { cardApi } from '@/api/card'
import {
  customizeApi,
  type BasicProfileFull,
  type GamepadConfigDto,
  type MsSkillGroupDto,
  type NaviItemDto,
  type NaviProfileDto,
  type PlayerLevelProfileFull,
  type StickerDto,
  type TrainingProfileDto,
} from '@/api/customize'
import { recordsApi, type CardBattleSummaryFull } from '@/api/records'
import type { FavouriteMs } from '@/api/types'
import CustomizeBgm from '@/components/customize/CustomizeBgm.vue'
import CustomizeCommunication, {
  type CustomMessageGroupSettingDto,
} from '@/components/customize/CustomizeCommunication.vue'
import CustomizeFavouriteMs from '@/components/customize/CustomizeFavouriteMs.vue'
import CustomizeGamepad from '@/components/customize/CustomizeGamepad.vue'
import CustomizeGauge from '@/components/customize/CustomizeGauge.vue'
import CustomizeLevelDisplay from '@/components/customize/CustomizeLevelDisplay.vue'
import CustomizeMarker from '@/components/customize/CustomizeMarker.vue'
import CustomizeMsCostume from '@/components/customize/CustomizeMsCostume.vue'
import CustomizeMsSkin from '@/components/customize/CustomizeMsSkin.vue'
import CustomizeName from '@/components/customize/CustomizeName.vue'
import CustomizeNavi from '@/components/customize/CustomizeNavi.vue'
import CustomizeQuickStart from '@/components/customize/CustomizeQuickStart.vue'
import CustomizeRadar from '@/components/customize/CustomizeRadar.vue'
import CustomizeReplayConfig from '@/components/customize/CustomizeReplayConfig.vue'
import CustomizeRouteBattle from '@/components/customize/CustomizeRouteBattle.vue'
import CustomizeStickerHub from '@/components/customize/CustomizeStickerHub.vue'
import CustomizeTitle from '@/components/customize/CustomizeTitle.vue'
import CustomizeTraining from '@/components/customize/CustomizeTraining.vue'
import StickerEditor from '@/components/customize/StickerEditor.vue'
import type { AggregatedMobileSuit } from '@/components/OfficialMobileSuitList.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const catalog = useCatalogStore()
const toast = useToastStore()

const BASIC_SECTIONS = new Set(['name', 'favms', 'message', 'training', 'quickstart', 'radar', 'marker', 'replayconfig'])

const chipId = computed(() => String(route.params.chipId || ''))
const section = computed(() => String(route.params.section || '').toLowerCase())
const queryMsId = computed(() => Number(route.query.ms || 0))

const loading = ref(true)
const saving = ref(false)
const error = ref<string | null>(null)
const hideSectionBack = ref(false)

const basicProfile = ref<BasicProfileFull>({})
const playerLevel = ref<PlayerLevelProfileFull>({
  roundLevel: 0,
  playerLevel: 1,
  currentExp: 0,
  badgeId: 0,
  ableToStepUpRound: false,
})
const gamepadConfig = ref<GamepadConfigDto>({
  xKey: 1,
  yKey: 2,
  aKey: 3,
  bKey: 4,
  lbKey: 5,
  rbKey: 6,
  ltKey: 7,
  rtKey: 8,
  lsbKey: 0,
  rsbKey: 9,
  gamePadStyle: 2,
  commandDispConfig: 0,
})
const trainingProfile = ref<TrainingProfileDto>({
  mstMobileSuitId: 0,
  burstType: 0,
  cpuLevel: 0,
  exBurstGauge: 0,
  damageDisplay: true,
  cpuAutoGuard: true,
  commandGuideDisplay: 0,
  armor: 0,
  cpuAutoHeal: false,
  exOverLimit: false,
  fastReload: false,
})
const naviProfile = ref<NaviProfileDto>({
  defaultUiNaviId: 0,
  defaultBattleNaviId: 0,
  battleNavAdviseFlag: false,
  battleNavNotifyFlag: false,
  userNavis: [],
})
const favourites = ref<FavouriteMs[]>([])
const skillGroups = ref<MsSkillGroupDto[]>([])
const battleSummary = ref<CardBattleSummaryFull | null>(null)

function emptySticker(msId = 0): StickerDto {
  return {
    mobileSuitId: msId,
    stickerBackgroundId: 0,
    stickerEffectId: 0,
    tracker1: 0,
    tracker2: 0,
    tracker3: 0,
    pilotImageDispFlag: false,
    cutinImageUseFlag: false,
    subBackgroundId: 0,
    poseId: 0,
    poseIds: [0],
    costumeIds: [0],
    basePanelId: 0,
    commentPartsAId: 0,
    commentPartsBId: 0,
  }
}

const defaultSticker = ref<StickerDto>(emptySticker(0))
const msStickers = ref<StickerDto[]>([])
const activeMsSticker = ref<StickerDto>(emptySticker(0))

const messageSetting = ref<CustomMessageGroupSettingDto>({
  messagePosition: 0,
  allowReceiveMessage: true,
  commandMessageAutoFlag: false,
  playingStampFlag: true,
  soloGroup: {
    startMessage: { messageText: '', uniqueMessageId: 0 },
    upMessage: { messageText: '', uniqueMessageId: 0 },
    downMessage: { messageText: '', uniqueMessageId: 0 },
    leftMessage: { messageText: '', uniqueMessageId: 0 },
    rightMessage: { messageText: '', uniqueMessageId: 0 },
    endMessage: { messageText: '', uniqueMessageId: 0 },
  },
  teamGroup: {
    startMessage: { messageText: '', uniqueMessageId: 0 },
    upMessage: { messageText: '', uniqueMessageId: 0 },
    downMessage: { messageText: '', uniqueMessageId: 0 },
    leftMessage: { messageText: '', uniqueMessageId: 0 },
    rightMessage: { messageText: '', uniqueMessageId: 0 },
    endMessage: { messageText: '', uniqueMessageId: 0 },
  },
  instantTeamGroup: {
    startMessage: { messageText: '', uniqueMessageId: 0 },
    upMessage: { messageText: '', uniqueMessageId: 0 },
    downMessage: { messageText: '', uniqueMessageId: 0 },
    leftMessage: { messageText: '', uniqueMessageId: 0 },
    rightMessage: { messageText: '', uniqueMessageId: 0 },
    endMessage: { messageText: '', uniqueMessageId: 0 },
  },
  soloSets: [],
  teamSets: [],
  instantTeamSets: [],
  soloSetIndex: 0,
  teamSetIndex: 0,
  instantTeamSetIndex: 0,
})
const aggregatedMobileSuits = ref<AggregatedMobileSuit[]>([])

const backHref = computed(() => {
  if (['leveldisplay', 'routebattle', 'gamepad'].includes(section.value)) return '/'
  if (BASIC_SECTIONS.has(section.value)) return `/Cards/Customize/${encodeURIComponent(chipId.value)}/basic`
  if (['sticker', 'mssticker'].includes(section.value)) return `/Cards/Customize/${encodeURIComponent(chipId.value)}/stickers`
  return `/Cards/Customize/${encodeURIComponent(chipId.value)}/customize`
})

const sectionTitle = computed(() => {
  const map: Record<string, string> = {
    name: 'playername_title',
    favms: 's_favorite',
    message: 's_communication',
    training: 's_training',
    quickstart: 's_quickstart',
    radar: 's_radar',
    marker: 's_marker',
    gauge: 's_gameui',
    title: 's_title',
    navi: 's_navigator',
    mscostume: 's_costume',
    msskin: 's_mscolor',
    bgm: 's_bgm',
    sticker: 's_preset_sticker',
    stickers: 's_player_sticker',
    mssticker: 's_ms_sticker',
    gamepad: 's_gamepad',
    routebattle: 's_route_battle',
    replayconfig: 's_replay_config',
    leveldisplay: 's_level_display',
  }
  return t(map[section.value] || 'customizationheader')
})

async function loadMobileSuitsWithStats(code: string, chip: string) {
  const [msCat, used, battleSum] = await Promise.all([
    catalog.load<Array<AggregatedMobileSuit>>('mobileSuits').catch(() => []),
    customizeApi.getUsedMobileSuitData(code, chip).catch(() => []),
    recordsApi.getBattleSummaryFull(code, chip).catch(() => null),
  ])

  skillGroups.value = used || []
  battleSummary.value = battleSum

  const battleMap = new Map<number, { battleCount: number; winCount: number; winRate: number }>()
  for (const r of battleSum?.mobileSuits || []) {
    battleMap.set(r.mstMobileSuitId, r)
  }
  const usedMap = new Map<number, number>()
  for (const u of used || []) {
    usedMap.set(u.mstMobileSuitId, u.msUsedNum)
  }

  aggregatedMobileSuits.value = (msCat || []).map((ms) => {
    const rec = battleMap.get(ms.Id)
    return {
      ...ms,
      masteryPoint: ms.Id === 0 ? -1 : (usedMap.get(ms.Id) ?? 0),
      totalBattleCount: rec?.battleCount ?? 0,
      winCount: rec?.winCount ?? 0,
      winRate: rec?.winRate ?? 0,
    }
  })
}

async function loadSectionData() {
  hideSectionBack.value = false
  const code = auth.accessCode.trim()
  const chip = chipId.value.trim()
  if (!code) {
    await router.replace('/SingularCardLogin')
    return
  }

  loading.value = true
  error.value = null

  try {
    const s = section.value
    if (['name', 'leveldisplay', 'quickstart', 'radar', 'marker', 'gauge', 'title'].includes(s)) {
      const [bp, lv] = await Promise.all([
        customizeApi.getBasicProfile(code, chip),
        s === 'leveldisplay' ? customizeApi.getPlayerLevelProfile(code, chip) : Promise.resolve(null),
      ])
      basicProfile.value = bp || {}
      if (lv) playerLevel.value = lv
    } else if (s === 'bgm') {
      const [bp, favs] = await Promise.all([
        customizeApi.getBasicProfile(code, chip),
        cardApi.getAllFavouriteMs(code, chip),
      ])
      basicProfile.value = bp || {}
      favourites.value = favs || []
    } else if (s === 'navi') {
      naviProfile.value = await customizeApi.getNaviProfile(code, chip)
    } else if (s === 'mscostume' || s === 'msskin') {
      skillGroups.value = (await customizeApi.getUsedMobileSuitData(code, chip)) || []
    } else if (s === 'stickers') {
      favourites.value = (await cardApi.getAllFavouriteMs(code, chip)) || []
    } else if (s === 'sticker') {
      const [bp, lv, sum, st] = await Promise.all([
        customizeApi.getBasicProfile(code, chip),
        customizeApi.getPlayerLevelProfile(code, chip),
        recordsApi.getBattleSummaryFull(code, chip).catch(() => null),
        customizeApi.getDefaultSticker(code, chip),
      ])
      basicProfile.value = bp || {}
      playerLevel.value = lv
      battleSummary.value = sum
      defaultSticker.value = { ...emptySticker(0), ...(st || {}) }
    } else if (s === 'mssticker') {
      const [bp, lv, sum, list] = await Promise.all([
        customizeApi.getBasicProfile(code, chip),
        customizeApi.getPlayerLevelProfile(code, chip),
        recordsApi.getBattleSummaryFull(code, chip).catch(() => null),
        customizeApi.getMobileSuitStickers(code, chip),
      ])
      basicProfile.value = bp || {}
      playerLevel.value = lv
      battleSummary.value = sum
      msStickers.value = list || []
      const targetMs = queryMsId.value || msStickers.value[0]?.mobileSuitId || 1
      let found = msStickers.value.find((x) => x.mobileSuitId === targetMs)
      if (!found) {
        found = emptySticker(targetMs)
        msStickers.value.push(found)
      }
      activeMsSticker.value = found
    } else if (s === 'gamepad') {
      gamepadConfig.value = await customizeApi.getGamepadConfig(code, chip)
    } else if (s === 'training') {
      const [tp] = await Promise.all([
        customizeApi.getTrainingProfile(code, chip),
        loadMobileSuitsWithStats(code, chip),
      ])
      trainingProfile.value = tp
    } else if (s === 'routebattle') {
      await loadMobileSuitsWithStats(code, chip)
    } else if (s === 'favms') {
      const [favs] = await Promise.all([
        cardApi.getAllFavouriteMs(code, chip),
        loadMobileSuitsWithStats(code, chip),
      ])
      favourites.value = favs || []
    } else if (s === 'message') {
      messageSetting.value = await customizeApi.getCustomMessageGroupSetting<CustomMessageGroupSettingDto>(code, chip)
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

async function runSave(action: () => Promise<{ success: boolean }>, _hintKey: string) {
  if (saving.value) return
  saving.value = true
  const label = sectionTitle.value
  const backTo = backHref.value
  try {
    const res = await action()
    if (res?.success) {
      toast.success(`${label}保存成功`, { backTo })
    } else {
      toast.error(`${label}保存失败`, { backTo })
    }
  } catch (e) {
    const detail = e instanceof Error ? e.message : String(e)
    toast.error(`${label}保存失败：${detail}`, { backTo })
  } finally {
    saving.value = false
  }
}

const saveBasicProfile = () =>
  runSave(() => customizeApi.updateBasicProfile(auth.accessCode, chipId.value, basicProfile.value), 'save_hint_cardinfo')

const saveGamepad = () =>
  runSave(() => customizeApi.upsertGamepadConfig(auth.accessCode, chipId.value, gamepadConfig.value), 'save_hint_gamepadconfig')

const saveTraining = () =>
  runSave(() => customizeApi.saveTrainingProfile(auth.accessCode, chipId.value, trainingProfile.value), 'save_hint_training_profile')

const saveFavourites = () =>
  runSave(() => customizeApi.updateAllFavouriteMs(auth.accessCode, chipId.value, favourites.value), 'save_hint_favms')

const saveMessages = () =>
  runSave(() => customizeApi.updateCustomMessageGroupSetting(auth.accessCode, chipId.value, messageSetting.value), 'save_hint_commconfig')

const saveNaviProfile = () =>
  runSave(
    () =>
      customizeApi.upsertNaviProfile(auth.accessCode, chipId.value, {
        defaultBattleNaviId: naviProfile.value.defaultBattleNaviId,
        defaultUiNaviId: naviProfile.value.defaultUiNaviId,
        battleNavAdviseFlag: naviProfile.value.battleNavAdviseFlag,
        battleNavNotifyFlag: naviProfile.value.battleNavNotifyFlag,
      }),
    'save_hint_navinfo',
  )

const saveNaviCostumes = (navis: NaviItemDto[]) =>
  runSave(() => customizeApi.updateAllNaviCostume(auth.accessCode, chipId.value, navis), 'save_hint_navcostume')

const saveMsCostumes = (list: MsSkillGroupDto[]) =>
  runSave(() => customizeApi.updateAllMsCostume(auth.accessCode, chipId.value, list), 'save_hint_mscostume')

const saveMsSkins = (list: MsSkillGroupDto[]) =>
  runSave(() => customizeApi.updateAllMsSkin(auth.accessCode, chipId.value, list), 'save_hint_msskin')

const saveDefaultSticker = () =>
  runSave(() => customizeApi.updateDefaultSticker(auth.accessCode, chipId.value, defaultSticker.value), 'save_hint_default_sticker')

const saveMsStickers = () =>
  runSave(() => customizeApi.upsertMobileSuitStickers(auth.accessCode, chipId.value, msStickers.value), 'save_hint_ms_sticker')

onMounted(loadSectionData)
watch([chipId, section, queryMsId], loadSectionData)
</script>

<template>
  <div v-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="pa-m">{{ error }}</li></ul>
  </div>

  <div v-else-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="pa-m">...</li></ul>
  </div>

  <template v-else>
    <h2>
      <p class="header-title"><span class="category-icon setting"></span>{{ sectionTitle }}</p>
    </h2>

    <!-- 角色/玩家设置 -->
    <CustomizeName v-if="section === 'name'" :chip-id="chipId" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeLevelDisplay v-else-if="section === 'leveldisplay'" :profile="basicProfile" :player-level="playerLevel" :saving="saving" @save="saveBasicProfile" />
    <CustomizeQuickStart v-else-if="section === 'quickstart'" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeRadar v-else-if="section === 'radar'" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeMarker v-else-if="section === 'marker'" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeReplayConfig v-else-if="section === 'replayconfig'" :chip-id="chipId" />
    <CustomizeGamepad v-else-if="section === 'gamepad'" :config="gamepadConfig" :saving="saving" @save="saveGamepad" />
    <CustomizeTraining
      v-else-if="section === 'training'"
      :profile="trainingProfile"
      :mobile-suits="aggregatedMobileSuits"
      :saving="saving"
      @save="saveTraining"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeRouteBattle
      v-else-if="section === 'routebattle'"
      :chip-id="chipId"
      :mobile-suits="aggregatedMobileSuits"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeFavouriteMs
      v-else-if="section === 'favms'"
      :favourites="favourites"
      :mobile-suits="aggregatedMobileSuits"
      :saving="saving"
      @save="saveFavourites"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeCommunication
      v-else-if="section === 'message'"
      :setting="messageSetting"
      :saving="saving"
      @save="saveMessages"
      @sub-view-changed="hideSectionBack = $event"
    />

    <!-- 客制化设置 -->
    <CustomizeGauge v-else-if="section === 'gauge'" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeTitle v-else-if="section === 'title'" :profile="basicProfile" :saving="saving" @save="saveBasicProfile" />
    <CustomizeBgm
      v-else-if="section === 'bgm'"
      :profile="basicProfile"
      :favourites="favourites"
      :saving="saving"
      @save-profile="saveBasicProfile"
      @save-favourites="saveFavourites"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeNavi
      v-else-if="section === 'navi'"
      :profile="naviProfile"
      :saving="saving"
      @save-profile="saveNaviProfile"
      @save-costumes="saveNaviCostumes"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeMsCostume
      v-else-if="section === 'mscostume'"
      :skill-groups="skillGroups"
      :saving="saving"
      @save="saveMsCostumes"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeMsSkin
      v-else-if="section === 'msskin'"
      :skill-groups="skillGroups"
      :saving="saving"
      @save="saveMsSkins"
      @sub-view-changed="hideSectionBack = $event"
    />
    <CustomizeStickerHub v-else-if="section === 'stickers'" :chip-id="chipId" :favourites="favourites" />
    <StickerEditor
      v-else-if="section === 'sticker'"
      :chip-id="chipId"
      :sticker="defaultSticker"
      :is-common="true"
      :mobile-suit-id="0"
      :profile="basicProfile"
      :player-level="playerLevel"
      :summary="battleSummary"
      :saving="saving"
      @save="saveDefaultSticker"
      @sub-view-changed="hideSectionBack = $event"
    />
    <StickerEditor
      v-else-if="section === 'mssticker'"
      :chip-id="chipId"
      :sticker="activeMsSticker"
      :is-common="false"
      :mobile-suit-id="activeMsSticker.mobileSuitId"
      :profile="basicProfile"
      :player-level="playerLevel"
      :summary="battleSummary"
      :saving="saving"
      @save="saveMsStickers"
      @sub-view-changed="hideSectionBack = $event"
    />

    <div v-else class="box">
      <h3><p>Unknown section</p></h3>
      <ul><li class="item pa-m">{{ section }}</li></ul>
    </div>

    <div v-if="!hideSectionBack" class="box">
      <ul>
        <li class="item">
          <RouterLink :to="backHref" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
