export interface LocalizedCatalogItem {
  Id: number
  Value?: string
  ValueJP?: string
  ValueCN?: string
  ValueTC?: string
  ValueTC2?: string
}

export function pickLocalizedValue(item: LocalizedCatalogItem | undefined, locale: string): string {
  if (!item) return ''
  const picked = (() => {
    switch (locale) {
      case 'ja':
        return item.ValueJP
      case 'zh-Hans':
        return item.ValueCN
      case 'zh-Hant':
        return item.ValueTC
      case 'zh-Hant-TW':
        return item.ValueTC2
      case 'en-US':
      default:
        return item.Value
    }
  })()
  return picked || item.Value || item.ValueCN || item.ValueJP || ''
}

export function getCostClass(cost: number): string {
  switch (cost) {
    case 3000:
      return 'cost30'
    case 2500:
      return 'cost25'
    case 2000:
      return 'cost20'
    case 1500:
      return 'cost15'
    default:
      return ''
  }
}

export function getMasteryClass(points: number): string {
  if (points >= 10000) return 'legend'
  if (points >= 6000) return 'master'
  if (points >= 5000) return 'gold5'
  if (points >= 4500) return 'gold4'
  if (points >= 4000) return 'gold3'
  if (points >= 3500) return 'gold2'
  if (points >= 3000) return 'gold1'
  if (points >= 2500) return 'silver5'
  if (points >= 2100) return 'silver4'
  if (points >= 1800) return 'silver3'
  if (points >= 1500) return 'silver2'
  if (points >= 1250) return 'silver1'
  if (points >= 1000) return 'bronze5'
  if (points >= 750) return 'bronze4'
  if (points >= 550) return 'bronze3'
  if (points >= 400) return 'bronze2'
  if (points >= 300) return 'bronze1'
  if (points >= 200) return 'blue5'
  if (points >= 100) return 'blue4'
  if (points >= 50) return 'blue3'
  if (points >= 10) return 'blue2'
  if (points >= 1) return 'blue1'
  return 'blue0'
}

const GROUP_POINT_TIERS: Array<[number, number]> = [
  [70000, 32],
  [35000, 31],
  [31500, 30],
  [28000, 29],
  [24500, 28],
  [21000, 27],
  [17500, 26],
  [16100, 25],
  [14700, 24],
  [13300, 23],
  [11900, 22],
  [10500, 21],
  [9100, 20],
  [8050, 19],
  [7000, 18],
  [5950, 17],
  [4900, 16],
  [3850, 15],
  [3150, 14],
  [2450, 13],
  [1750, 12],
  [1400, 11],
  [1050, 10],
  [700, 9],
  [490, 8],
  [350, 7],
  [210, 6],
  [140, 5],
  [70, 4],
  [35, 3],
  [10, 2],
]

export function groupPointLevel(points: number): number {
  for (const [threshold, level] of GROUP_POINT_TIERS) {
    if (points >= threshold) return level
  }
  return 1
}

export function classImage(classId: number, grade: number, isTeam = false): string | null {
  if (!classId || classId <= 0) return null
  let tier = Math.min(Math.max(Math.trunc(classId), 1), 4)
  if (isTeam && tier < 2) tier = 2
  const rawGrade = Math.trunc(grade || 0)
  const maxGrade = tier === 4 ? 11 : 10
  const g = Math.min(Math.max(rawGrade <= 0 ? 1 : rawGrade, 1), maxGrade)
  return `/images/player/class/${tier}_${g}.webp`
}

export function formatRate(wins: number, total: number, digits = 1): string {
  if (!total || total <= 0) return (0).toFixed(digits)
  return ((wins * 100) / total).toFixed(digits)
}

export function formatTimestamp(unixSeconds: number, pattern: 'dateTime' | 'md' | 'ymdHm' = 'dateTime'): string {
  if (!unixSeconds) return '—'
  const d = new Date(unixSeconds * 1000)
  if (Number.isNaN(d.getTime())) return '—'
  const yyyy = d.getFullYear()
  const mm = String(d.getMonth() + 1).padStart(2, '0')
  const dd = String(d.getDate()).padStart(2, '0')
  const hh = String(d.getHours()).padStart(2, '0')
  const min = String(d.getMinutes()).padStart(2, '0')

  if (pattern === 'md') return `${mm}/${dd}`
  if (pattern === 'ymdHm') return `${yyyy}/${mm}/${dd} ${hh}:${min}`
  return `${yyyy}-${mm}-${dd} ${hh}:${min}`
}
