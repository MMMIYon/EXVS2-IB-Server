import { http } from './http'
import type { BasicProfile, BasicResponse, FavouriteMs, PortalResult } from './types'

export interface BasicProfileFull extends BasicProfile {
  userId?: number
  openEchelon?: number
  subTitle1?: BasicProfile['defaultTitle']
  subTitle2?: BasicProfile['defaultTitle']
  triadTitle?: BasicProfile['defaultTitle']
  classMatchTitle?: BasicProfile['defaultTitle']
  isFixedRadar?: boolean
  enableQuickStart?: boolean
  markerColorId?: number
  gp?: number
  bgmSafeMode?: boolean
}

export interface PlayerLevelProfileFull {
  roundLevel: number
  playerLevel: number
  currentExp: number
  badgeId: number
  ableToStepUpRound: boolean
  expRequirement?: {
    round1Exp: number
  }
}

export interface GamepadConfigDto {
  xKey: number
  yKey: number
  aKey: number
  bKey: number
  lbKey: number
  rbKey: number
  ltKey: number
  rtKey: number
  lsbKey: number
  rsbKey: number
  gamePadStyle: number
  commandDispConfig: number
}

export interface TrainingProfileDto {
  mstMobileSuitId: number
  burstType: number
  cpuLevel: number
  exBurstGauge: number
  damageDisplay: boolean
  cpuAutoGuard: boolean
  commandGuideDisplay: number
  armor: number
  cpuAutoHeal: boolean
  exOverLimit: boolean
  fastReload: boolean
}

export interface ReplayConfigDto {
  view1: number
  view2Player: number
  view2Team: number
  useCustomizeBgmFlag: number
  timeline: number
  hideName: number
}

export interface RouteBattleSettingDto {
  partnerMobileSuitId: number
  burstType: number
  useOptions: boolean
  battleOption1: number
  battleOption2: number
  battleOption3: number
  ownedPoints: number
}

export interface MsSkillGroupDto {
  mstMobileSuitId: number
  msUsedNum: number
  costumeId?: number
  skinId?: number
  triadBuddyPoint?: number
}

export interface NaviItemDto {
  id: number
  costumeId: number
  familiarity: number
}

export interface NaviProfileDto {
  defaultUiNaviId: number
  defaultBattleNaviId: number
  battleNavAdviseFlag: boolean
  battleNavNotifyFlag: boolean
  userNavis?: NaviItemDto[]
}

export interface StickerDto {
  mobileSuitId: number
  stickerBackgroundId: number
  stickerEffectId: number
  tracker1: number
  tracker2: number
  tracker3: number
  pilotImageDispFlag: boolean
  cutinImageUseFlag: boolean
  subBackgroundId: number
  poseId: number
  poseIds: number[]
  costumeIds: number[]
  basePanelId: number
  commentPartsAId: number
  commentPartsBId: number
}

export const customizeApi = {
  getBasicProfile(accessCode: string, chipId: string) {
    return http.get<BasicProfileFull>(
      `/ui/card/getBasicDisplayProfile/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  updateBasicProfile(accessCode: string, chipId: string, basicProfile: BasicProfileFull) {
    return http.post<BasicResponse>('/ui/card/updateBasicProfile', {
      accessCode,
      chipId,
      basicProfile,
    })
  },

  getPlayerLevelProfile(accessCode: string, chipId: string) {
    return http.get<PlayerLevelProfileFull>(
      `/ui/player-level/getPlayerLevelProfile/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getGamepadConfig(accessCode: string, chipId: string) {
    return http.get<GamepadConfigDto>(
      `/ui/gamepad/getGamepadConfig/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  upsertGamepadConfig(accessCode: string, chipId: string, gamepadConfig: GamepadConfigDto) {
    return http.post<BasicResponse>('/ui/gamepad/upsertGamepadConfig', {
      accessCode,
      chipId,
      gamepadConfig,
    })
  },

  getTrainingProfile(accessCode: string, chipId: string) {
    return http.get<TrainingProfileDto>(
      `/ui/training/get/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  saveTrainingProfile(accessCode: string, chipId: string, trainingProfile: TrainingProfileDto) {
    return http.post<BasicResponse>('/ui/training/save', {
      accessCode,
      chipId,
      trainingProfile,
    })
  },

  getReplayConfig(accessCode: string, chipId: string) {
    return http.get<PortalResult<ReplayConfigDto>>(
      `/ui/portal/replay-config/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  saveReplayConfig(accessCode: string, chipId: string, payload: ReplayConfigDto) {
    return http.post<PortalResult<ReplayConfigDto>>('/ui/portal/replay-config', {
      accessCode,
      chipId,
      ...payload,
    })
  },

  getRouteBattle(accessCode: string, chipId: string) {
    return http.get<PortalResult<RouteBattleSettingDto>>(
      `/ui/portal/route-battle/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  saveRouteBattle(
    accessCode: string,
    chipId: string,
    payload: Omit<RouteBattleSettingDto, 'ownedPoints'>,
  ) {
    return http.post<PortalResult<RouteBattleSettingDto>>('/ui/portal/route-battle', {
      accessCode,
      chipId,
      ...payload,
    })
  },

  getUsedMobileSuitData(accessCode: string, chipId: string) {
    return http.get<MsSkillGroupDto[]>(
      `/ui/mobileSuit/getUsedMobileSuitData/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  updateAllFavouriteMs(accessCode: string, chipId: string, favouriteMsList: FavouriteMs[]) {
    return http.post<BasicResponse>('/ui/mobileSuit/updateAllFavouriteMs', {
      accessCode,
      chipId,
      favouriteMsList,
    })
  },

  getCustomMessageGroupSetting<T = unknown>(accessCode: string, chipId: string) {
    return http.get<T>(
      `/ui/message/getCustomMessageGroupSetting/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  updateCustomMessageGroupSetting<T = unknown>(accessCode: string, chipId: string, messageSetting: T) {
    return http.post<BasicResponse>('/ui/message/upsertCustomMessages', {
      accessCode,
      chipId,
      messageSetting,
    })
  },

  getNaviProfile(accessCode: string, chipId: string) {
    return http.get<NaviProfileDto>(
      `/ui/navi/getNaviProfile/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  upsertNaviProfile(
    accessCode: string,
    chipId: string,
    payload: Pick<
      NaviProfileDto,
      'defaultBattleNaviId' | 'defaultUiNaviId' | 'battleNavAdviseFlag' | 'battleNavNotifyFlag'
    >,
  ) {
    return http.post<BasicResponse>('/ui/navi/upsertNaviProfile', {
      accessCode,
      chipId,
      ...payload,
    })
  },

  updateAllNaviCostume(accessCode: string, chipId: string, navis: NaviItemDto[]) {
    return http.post<BasicResponse>('/ui/navi/updateAllNaviCostume', {
      accessCode,
      chipId,
      navis,
    })
  },

  updateAllMsCostume(accessCode: string, chipId: string, msSkillGroup: MsSkillGroupDto[]) {
    return http.post<BasicResponse>('/ui/mobileSuit/updateAllMsCostume', {
      accessCode,
      chipId,
      msSkillGroup,
    })
  },

  updateAllMsSkin(accessCode: string, chipId: string, msSkillGroup: MsSkillGroupDto[]) {
    return http.post<BasicResponse>('/ui/mobileSuit/updateAllMsSkin', {
      accessCode,
      chipId,
      msSkillGroup,
    })
  },

  getDefaultSticker(accessCode: string, chipId: string) {
    return http.get<StickerDto>(
      `/ui/sticker/getDefaultSticker/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  updateDefaultSticker(accessCode: string, chipId: string, stickerDto: StickerDto) {
    return http.post<BasicResponse>('/ui/sticker/updateDefaultSticker', {
      accessCode,
      chipId,
      stickerDto,
    })
  },

  getMobileSuitStickers(accessCode: string, chipId: string) {
    return http.get<StickerDto[]>(
      `/ui/sticker/getMobileSuitStickers/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  upsertMobileSuitStickers(accessCode: string, chipId: string, msStickerList: StickerDto[]) {
    return http.post<BasicResponse>('/ui/sticker/upsertMobileSuitStickers', {
      accessCode,
      chipId,
      msStickerList,
    })
  },
}
