export interface BareboneCardProfile {
  cardId: number
  userName: string
  chipId: string
}

export interface CardAuthorizationRequest {
  cardId: number
  chipId: string
  accessCode: string
}

export interface BasicResponse {
  success: boolean
}

export interface NewsArticleDto {
  id: number
  category: string
  publishedAt: number
  titleZhHans: string
  titleZhHant: string
  titleZhHantTw: string
  titleJa: string
  titleEn: string
  bodyZhHans: string
  bodyZhHant: string
  bodyZhHantTw: string
  bodyJa: string
  bodyEn: string
}

export interface PortalResult<T> {
  success?: boolean
  message?: string
  data?: T
}

export interface PortalMailItem {
  id: number
  kind: string
  title: string
  body: string
  isRead: boolean
  relatedGroupId?: number
  createdAt?: number
}

export interface PortalMailPage {
  unread: number
  total: number
  page?: number
  pageSize?: number
  items: PortalMailItem[]
}

export interface TitleDto {
  textId?: number
  backgroundPartsId?: number
  effectId?: number
  ornamentId?: number
  customText?: string
}

export interface BasicProfile {
  userName?: string
  defaultTitle?: TitleDto | null
  openRecord?: number
  openEchelon?: number
  openSkillpoint?: boolean
  defaultGaugeDesignId?: number
  defaultBgmPlayingMethod?: number
  defaultBgmList?: number[]
  stageRandoms?: number[]
  distinctTeamFormationToken?: string
}

export interface PlayerLevelProfile {
  playerLevel: number
  playerExp?: number
  badgeId: number
  prestigeId?: number
  openPlayerLevel?: boolean
}

export interface BattleCounter {
  battleCount: number
  winCount: number
  winRate?: number
}

export interface ClassRankInfo {
  classId: number
  grade: number
}

export interface MobileSuitSummaryItem {
  mstMobileSuitId: number
  masteryPoint: number
}

export interface CardBattleSummary {
  total?: BattleCounter
  classMatchSolo?: BattleCounter
  classMatchTeam?: BattleCounter
  offlineSolo?: BattleCounter
  offlineTeam?: BattleCounter
  soloClass?: ClassRankInfo | null
  teamClass?: ClassRankInfo | null
  mobileSuits?: MobileSuitSummaryItem[]
}

export interface FavouriteMs {
  msId: number
  gaugeDesignId?: number
  bgmPlayingMethod?: number
  bgmList?: number[]
  battleNaviId?: number
  burstType?: number
}

export interface PortalGroupMemberView {
  cardId: number
  name: string
  role: number
  isSelf: boolean
  msId: number
  playerLevel: number
  badgeId: number
  openPlayerLevel: boolean
  soloClassId: number
  soloGrade: number
  teamClassId: number
  teamGrade: number
  battleCount: number
  winCount: number
  lastPlayedAt: number
  teamName: string
  teamWin: number
  teamLose: number
  groupTagPoint: number
}

export interface PortalGroupView {
  groupId: number
  name: string
  description: string
  memberCount: number
  isLeader: boolean
  recruiting: boolean
  groupRank: number
  totalGroupWin: number
  totalGroupLose: number
  totalGroupTagPoint: number
  maxTeamName: string
  maxTeamPoint: number
  emblemBaseId: number
  emblemPartsId: number
  emblemEffectId: number
  plateId?: number
  members?: PortalGroupMemberView[]
}

export interface PortalGroupPage {
  items: PortalGroupView[]
  total: number
  page: number
  pageSize: number
}

export interface PortalGroupAssetItem {
  id: number
  name: string
}

export interface PortalGroupAssetsView {
  bases: PortalGroupAssetItem[]
  parts: PortalGroupAssetItem[]
  effects: PortalGroupAssetItem[]
}

export interface PortalTokenView {
  token: string
  expiresAt: string
}

export interface PrivacyView {
  recordDisplayMode: number
  openRecord?: boolean
  openEchelon: boolean
  openGroupInfo: boolean
  openFriendInfo: boolean
  openEmailInfo: boolean
  contactQq?: string | null
  hiddenStickerBackgrounds?: number[]
  hiddenStickerEffects?: number[]
}

export interface SavePrivacyRequest {
  accessCode: string
  chipId: string
  recordDisplayMode: number
  openRecord: boolean
  openEchelon: boolean
  openGroupInfo: boolean
  openFriendInfo: boolean
  openEmailInfo: boolean
  contactQq: string
}

export interface PortalTagTeamView {
  partnerCardId: number
  partnerMsId: number
  partnerName: string
  partnerPlayerLevel: number
  partnerBadgeId: number
  partnerOpenPlayerLevel: boolean
  partnerSoloClassId: number
  partnerSoloGrade: number
  partnerTeamClassId: number
  partnerTeamGrade: number
  partnerWin: number
  partnerLose: number
  lastPlayedAt: number
  teamName: string
  teamWin: number
  teamLose: number
  onlineTag: boolean
  groupTagPoint: number
}

export function pickNewsTitle(article: NewsArticleDto, locale: string): string {
  const value = (() => {
    switch (locale) {
      case 'ja':
        return article.titleJa
      case 'en-US':
        return article.titleEn
      case 'zh-Hant':
        return article.titleZhHant
      case 'zh-Hant-TW':
        return article.titleZhHantTw
      case 'zh-Hans':
        return article.titleZhHans
      default:
        return article.titleEn
    }
  })()
  return value && value.trim() ? value : article.titleZhHans
}

export function pickNewsBody(article: NewsArticleDto, locale: string): string {
  const value = (() => {
    switch (locale) {
      case 'ja':
        return article.bodyJa
      case 'en-US':
        return article.bodyEn
      case 'zh-Hant':
        return article.bodyZhHant
      case 'zh-Hant-TW':
        return article.bodyZhHantTw
      case 'zh-Hans':
        return article.bodyZhHans
      default:
        return article.bodyEn
    }
  })()
  return value && value.trim() ? value : article.bodyZhHans
}
