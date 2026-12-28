import { http } from './http'
import type { BattleCounter, ClassRankInfo, PortalResult } from './types'

export interface OfficialPlayerHeaderDto {
  cardId: number
  chipId: string
  userName: string
  playerLevelId: number
  badgeId: number
  favouriteMsId: number
  masteryPoint: number
  totalBattle: number
  totalWin: number
  msBattle: number
  msWin: number
  soloClassId: number
  soloGrade: number
  teamClassId: number
  teamGrade: number
}

export interface BattleModeStatistics {
  enemyDefeated: number
  enemyLost: number
  noDamageBattle: number
  allDestroyBattle: number
  perfectBattle: number
  tenConsecutiveWin: number
}

export interface MobileSuitBattleRecord {
  mstMobileSuitId: number
  battleCount: number
  winCount: number
  winRate: number
  masteryPoint: number
  enemyDefeatedCount?: number
  noDamageBattleCount?: number
  tenConsecutiveWinCount?: number
  givenDamage?: number
  exBurstDamage?: number
}

export interface BurstRecord {
  burstType: number
  battleCount: number
}

export interface CardBattleSummaryFull {
  total?: BattleCounter
  offlineSolo?: BattleCounter
  offlineTeam?: BattleCounter
  classMatchSolo?: BattleCounter
  classMatchTeam?: BattleCounter
  fes?: BattleCounter
  free?: BattleCounter
  soloClass?: ClassRankInfo & { rate?: number }
  teamClass?: ClassRankInfo & { rate?: number }
  mobileSuits?: MobileSuitBattleRecord[]
  bursts?: BurstRecord[]
  statistics?: {
    enemyDefeatedCount?: number
    noDamageBattleCount?: number
    tenConsecutiveWinCount?: number
  }
  offlineStatistics?: BattleModeStatistics
  classMatchStatistics?: BattleModeStatistics
}

export interface BattlePeriodWindows {
  today?: BattleCounter
  week?: BattleCounter
  month?: BattleCounter
}

export interface CardBattlePeriodSummary {
  overall?: BattlePeriodWindows
  classMatch?: BattlePeriodWindows
  offline?: BattlePeriodWindows
}

export interface MobileSuitServerRanksDto {
  battles: number
  wins: number
  winRate: number
  usage: number
  totalPlayers: number
}

export interface MobileSuitBattleStatsDto {
  battleCount: number
  winCount: number
  soloBattleCount: number
  soloWinCount: number
  teamBattleCount: number
  teamWinCount: number
  extendBattleCount: number
  fightingBattleCount: number
  shootingBattleCount: number
  windows?: BattlePeriodWindows
  serverRanks?: MobileSuitServerRanksDto | null
}

export interface BattleHistoryPlayer {
  mobileSuitId: number
  playerName: string
  hasCard: boolean
  consecutiveWinCount?: number
  burstType?: number
  cost?: number
  score?: number
}

export interface BattleHistorySummary {
  battleHistoryId: number
  playedAt: number
  battleMode: string
  isWin: boolean
  burstType?: number
  selfPlayer?: BattleHistoryPlayer
  teammate?: BattleHistoryPlayer
  opponents?: BattleHistoryPlayer[]
  damageStats?: {
    givenDamage?: number
    takenDamage?: number
  }
}

export interface BattleDayView {
  date: string
  battles: number
  wins: number
  loses: number
}

export interface ClassRecordView {
  classId: number
  grade: number
  rate: number
  daily: BattleDayView[]
}

export const recordsApi = {
  getOfficialHeader(accessCode: string, chipId: string) {
    return http.get<OfficialPlayerHeaderDto>(
      `/ui/card/getOfficialHeader/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getBattleSummaryFull(accessCode: string, chipId: string) {
    return http.get<CardBattleSummaryFull>(
      `/ui/card/getBattleSummary/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getBattlePeriodSummary(accessCode: string, chipId: string) {
    return http.get<CardBattlePeriodSummary>(
      `/ui/card/getBattlePeriodSummary/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getMobileSuitRecords(accessCode: string, chipId: string, mode: string) {
    return http.get<MobileSuitBattleRecord[]>(
      `/ui/card/getMobileSuitRecords/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}?mode=${encodeURIComponent(mode)}`,
    )
  },

  getMobileSuitBattleStats(accessCode: string, chipId: string, msId: number) {
    return http.get<MobileSuitBattleStatsDto>(
      `/ui/card/getMobileSuitBattleStats/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}/${msId}`,
    )
  },

  getRecentBattleHistories(accessCode: string, chipId: string, date?: string) {
    const q = date ? `?date=${encodeURIComponent(date)}` : ''
    return http.get<BattleHistorySummary[]>(
      `/ui/battle-history/get-recent-battle-histories/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}${q}`,
    )
  },

  getBattleDays(accessCode: string, chipId: string, mode?: string | null) {
    const q = mode ? `?mode=${encodeURIComponent(mode)}` : ''
    return http.get<PortalResult<BattleDayView[]>>(
      `/ui/portal/battle/days/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}${q}`,
    )
  },

  getClassRecord(accessCode: string, chipId: string, side: 'solo' | 'team') {
    return http.get<PortalResult<ClassRecordView>>(
      `/ui/portal/battle/class/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}?side=${side}`,
    )
  },

  getBattleDetail<T = unknown>(accessCode: string, chipId: string, battleId: number) {
    return http.get<PortalResult<T>>(
      `/ui/portal/battle/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}/${battleId}`,
    )
  },

  getPracticeRecord<T = unknown>(accessCode: string, chipId: string) {
    return http.get<PortalResult<T>>(
      `/ui/portal/practice/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },

  getRouteRecord<T = unknown>(accessCode: string, chipId: string) {
    return http.get<PortalResult<T>>(
      `/ui/portal/battle/route/${encodeURIComponent(accessCode)}/${encodeURIComponent(chipId)}`,
    )
  },
}
