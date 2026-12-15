import type {
  BattleHistorySummary,
  BattlePeriodWindows,
  CardBattlePeriodSummary,
  CardBattleSummaryFull,
  MobileSuitBattleRecord,
  MobileSuitBattleStatsDto,
} from '@/api/records'
import type { BattleCounter } from '@/api/types'

export type BattleRecordScope = 'overall' | 'classmatch' | 'offline'

export interface BattleRecordLine {
  battle: number
  win: number
  winRate: number
}

export interface BattleRecordStats {
  total: BattleRecordLine
  solo: BattleRecordLine
  team: BattleRecordLine
  today: BattleRecordLine
  week: BattleRecordLine
  month: BattleRecordLine
  costUsage: number[]
  burstUsage: number[]
  soloTeamUsage: number[]
  enemyDefeated: number
  enemyLost: number
  noDamageBattle: number
  allDestroyBattle: number
  perfectBattle: number
  tenConsecutiveWin: number
  detailPartial: boolean
  distributionApproximate: boolean
}

const COST_BUCKETS = [1500, 2000, 2500, 3000]

function makeLine(battle: number, win: number): BattleRecordLine {
  return {
    battle,
    win,
    winRate: battle === 0 ? 0 : Math.round(((100 * win) / battle) * 100) / 100,
  }
}

function fromCounter(counter?: BattleCounter): BattleRecordLine {
  return makeLine(counter?.battleCount ?? 0, counter?.winCount ?? 0)
}

function combineCounters(...counters: Array<BattleCounter | undefined>): BattleRecordLine {
  let battle = 0
  let win = 0
  for (const c of counters) {
    battle += c?.battleCount ?? 0
    win += c?.winCount ?? 0
  }
  return makeLine(battle, win)
}

function buildRatio(values: number[]): number[] {
  const total = values.reduce((acc, v) => acc + v, 0)
  if (total <= 0) return values.map(() => 0)
  return values.map((v) => Math.round(((v / total) * 100) * 100) / 100)
}

function costBucketIndex(cost: number): number {
  return COST_BUCKETS.indexOf(cost)
}

function burstIndex(burstType?: number): number {
  if (burstType === 0) return 0 // Extend
  if (burstType === 1) return 1 // Fighting
  if (burstType === 2) return 2 // Shooting
  return -1
}

function matchesScope(history: BattleHistorySummary, scope: BattleRecordScope): boolean {
  const mode = (history.battleMode || '').toLowerCase()
  if (scope === 'classmatch') return mode.startsWith('classmatch')
  if (scope === 'offline') return mode.startsWith('offline')
  return true
}

function resolveWindows(
  periods: CardBattlePeriodSummary | null | undefined,
  scope: BattleRecordScope,
): BattlePeriodWindows | undefined {
  if (!periods) return undefined
  if (scope === 'classmatch') return periods.classMatch
  if (scope === 'offline') return periods.offline
  return periods.overall
}

export function buildBattleRecordStats(
  summary: CardBattleSummaryFull | null | undefined,
  histories: BattleHistorySummary[],
  scope: BattleRecordScope,
  costResolver: (msId: number) => number,
  periods?: CardBattlePeriodSummary | null,
): BattleRecordStats {
  const sum = summary ?? {}
  const scopedHistories = histories.filter((h) => matchesScope(h, scope))
  const windows = resolveWindows(periods, scope)

  const total =
    scope === 'classmatch'
      ? combineCounters(sum.classMatchSolo, sum.classMatchTeam)
      : scope === 'offline'
        ? combineCounters(sum.offlineSolo, sum.offlineTeam)
        : (sum.total?.battleCount ?? 0) > 0
          ? fromCounter(sum.total)
          : combineCounters(
              sum.offlineSolo,
              sum.offlineTeam,
              sum.classMatchSolo,
              sum.classMatchTeam,
              sum.fes,
              sum.free,
            )

  const solo =
    scope === 'classmatch'
      ? fromCounter(sum.classMatchSolo)
      : scope === 'offline'
        ? fromCounter(sum.offlineSolo)
        : combineCounters(sum.offlineSolo, sum.classMatchSolo, sum.free)

  const team =
    scope === 'classmatch'
      ? fromCounter(sum.classMatchTeam)
      : scope === 'offline'
        ? fromCounter(sum.offlineTeam)
        : combineCounters(sum.offlineTeam, sum.classMatchTeam)

  // COST usage
  const costCounts = [0, 0, 0, 0]
  if (scope === 'overall' && (sum.mobileSuits?.length ?? 0) > 0) {
    for (const r of sum.mobileSuits || []) {
      if (!r.battleCount) continue
      const idx = costBucketIndex(costResolver(r.mstMobileSuitId))
      if (idx >= 0) costCounts[idx] += r.battleCount
    }
  } else {
    for (const h of scopedHistories) {
      const idx = costBucketIndex(costResolver(h.selfPlayer?.mobileSuitId ?? 0))
      if (idx >= 0) costCounts[idx] += 1
    }
  }

  // Burst usage
  const burstCounts = [0, 0, 0]
  if (scope === 'overall' && (sum.bursts?.length ?? 0) > 0) {
    for (const b of sum.bursts || []) {
      const idx = burstIndex(b.burstType)
      if (idx >= 0) burstCounts[idx] += b.battleCount
    }
  } else {
    for (const h of scopedHistories) {
      const idx = burstIndex(h.burstType)
      if (idx >= 0) burstCounts[idx] += 1
    }
  }

  const offline = sum.offlineStatistics
  const classMatch = sum.classMatchStatistics
  const stat = sum.statistics

  let enemyDefeated = 0
  let enemyLost = 0
  let noDamageBattle = 0
  let allDestroyBattle = 0
  let perfectBattle = 0
  let tenConsecutiveWin = 0

  if (scope === 'overall') {
    enemyDefeated = stat?.enemyDefeatedCount ?? 0
    noDamageBattle = stat?.noDamageBattleCount ?? 0
    tenConsecutiveWin = stat?.tenConsecutiveWinCount ?? 0
    enemyLost = (offline?.enemyLost ?? 0) + (classMatch?.enemyLost ?? 0)
    allDestroyBattle = (offline?.allDestroyBattle ?? 0) + (classMatch?.allDestroyBattle ?? 0)
    perfectBattle = (offline?.perfectBattle ?? 0) + (classMatch?.perfectBattle ?? 0)
  } else if (scope === 'classmatch') {
    enemyDefeated = classMatch?.enemyDefeated ?? 0
    enemyLost = classMatch?.enemyLost ?? 0
    noDamageBattle = classMatch?.noDamageBattle ?? 0
    allDestroyBattle = classMatch?.allDestroyBattle ?? 0
    perfectBattle = classMatch?.perfectBattle ?? 0
    tenConsecutiveWin = classMatch?.tenConsecutiveWin ?? 0
  } else {
    enemyDefeated = offline?.enemyDefeated ?? 0
    enemyLost = offline?.enemyLost ?? 0
    noDamageBattle = offline?.noDamageBattle ?? 0
    allDestroyBattle = offline?.allDestroyBattle ?? 0
    perfectBattle = offline?.perfectBattle ?? 0
    tenConsecutiveWin = offline?.tenConsecutiveWin ?? 0
  }

  return {
    total,
    solo,
    team,
    today: fromCounter(windows?.today),
    week: fromCounter(windows?.week),
    month: fromCounter(windows?.month),
    costUsage: buildRatio(costCounts),
    burstUsage: buildRatio(burstCounts),
    soloTeamUsage: buildRatio([solo.battle, team.battle]),
    enemyDefeated,
    enemyLost,
    noDamageBattle,
    allDestroyBattle,
    perfectBattle,
    tenConsecutiveWin,
    detailPartial: false,
    distributionApproximate: scopedHistories.length < total.battle,
  }
}

export function buildMobileSuitRecordStats(
  record: MobileSuitBattleRecord | undefined,
  suitStats: MobileSuitBattleStatsDto | null | undefined,
  cost = 0,
): BattleRecordStats {
  const total = makeLine(suitStats?.battleCount ?? record?.battleCount ?? 0, suitStats?.winCount ?? record?.winCount ?? 0)
  const solo = makeLine(suitStats?.soloBattleCount ?? 0, suitStats?.soloWinCount ?? 0)
  const team = makeLine(suitStats?.teamBattleCount ?? 0, suitStats?.teamWinCount ?? 0)

  const costUsage = [0, 0, 0, 0]
  const cIdx = costBucketIndex(cost)
  if (cIdx >= 0) costUsage[cIdx] = 100

  return {
    total,
    solo,
    team,
    today: fromCounter(suitStats?.windows?.today),
    week: fromCounter(suitStats?.windows?.week),
    month: fromCounter(suitStats?.windows?.month),
    costUsage,
    burstUsage: buildRatio([
      suitStats?.extendBattleCount ?? 0,
      suitStats?.fightingBattleCount ?? 0,
      suitStats?.shootingBattleCount ?? 0,
    ]),
    soloTeamUsage: buildRatio([solo.battle, team.battle]),
    enemyDefeated: record?.enemyDefeatedCount ?? 0,
    enemyLost: 0,
    noDamageBattle: record?.noDamageBattleCount ?? 0,
    allDestroyBattle: 0,
    perfectBattle: 0,
    tenConsecutiveWin: record?.tenConsecutiveWinCount ?? 0,
    detailPartial: true,
    distributionApproximate: false,
  }
}

export function resolveMsFamiliarityId(
  familiarityList: Array<{ Id: number; MinimumPoint: number }>,
  points: number,
): number {
  let bestId = 0
  let bestMin = -1
  for (const item of familiarityList) {
    if (points >= item.MinimumPoint && item.MinimumPoint >= bestMin) {
      bestMin = item.MinimumPoint
      bestId = item.Id
    }
  }
  return bestId
}

export function classPlateImage(classId: number, grade: number, isTeam: boolean): string {
  if (!classId || classId <= 0) {
    return '/images/player/class/rank_class_01.png'
  }
  let tier = Math.min(4, Math.max(1, classId))
  if (isTeam && tier < 2) {
    tier = 2
  }
  const gradeName = grade >= 11 ? (tier >= 4 ? '11' : '10') : String(Math.min(10, Math.max(1, grade)))
  return `/images/player/class/${tier}_${gradeName}.webp`
}
