<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { customizeApi } from '@/api/customize'
import { http } from '@/api/http'
import { recordsApi } from '@/api/records'
import OfficialPlayerLevel from '@/components/OfficialPlayerLevel.vue'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import {
  getCostClass,
  getMasteryClass,
  pickLocalizedValue,
  type LocalizedCatalogItem,
} from '@/utils/gameFormat'

interface BattlePlayerView {
  cardId: number
  playerSlot: number
  playerName: string
  mobileSuitId: number
  mastery: number
  burstType: number
  levelId: number
  prestigeId: number
  scoreRank: number
  score: number
  killNum: number
  downNum: number
  givenDamage: number
  takenDamage: number
  totalExBurstDamage: number
}

interface BattleActionView {
  playerSlot: number
  frameTime: number
  actionType: number
}

interface BattleDetailView {
  playedAt: number
  elapsedSeconds: number
  self?: BattlePlayerView
  ally?: BattlePlayerView
  targets?: BattlePlayerView[]
  actions?: BattleActionView[]
}

interface TimeRange {
  start: number
  end: number
}

interface BurstRange extends TimeRange {
  burstClass: string
}

interface ParsedPlayer {
  player: BattlePlayerView
  isSelfTeam: boolean
  actions: BattleActionView[]
  exAvailableRanges: TimeRange[]
  exBurstRanges: BurstRange[]
  ovActiveRanges: TimeRange[]
  ovAvailableRanges: TimeRange[]
  crossRanges: TimeRange[]
  downedPoints: number[]
}

interface MobileSuitCatalogItem extends LocalizedCatalogItem {
  Cost?: number
}

const FRAMES_PER_SECOND = 60
const CONTAINER_WIDTH = 519
const LEFT_PANEL_WIDTH = 47
const GROUP_HEIGHT = 47
const START_POSITION = 18.8383
const AVAILABLE_WIDTH = CONTAINER_WIDTH - LEFT_PANEL_WIDTH - 40
const END_POSITION = START_POSITION + AVAILABLE_WIDTH

const { t, locale } = useI18n()
const route = useRoute()
const auth = useAuthStore()
const catalog = useCatalogStore()

const activeTab = ref(1)
const loading = ref(true)
const error = ref<string | null>(null)
const detail = ref<BattleDetailView | null>(null)
const maxFrameTime = ref(7200)
const totalSeconds = ref(120)
const parsedPlayers = ref<ParsedPlayer[]>([])
const mobileSuits = ref<MobileSuitCatalogItem[]>([])
const selfBadgeId = ref(0)
const badgeByName = ref<Record<string, number>>({})

function resolvePlayerBadge(player: BattlePlayerView): number {
  if (auth.profile?.cardId && player.cardId === auth.profile.cardId && selfBadgeId.value > 0) {
    return selfBadgeId.value
  }
  if (player.prestigeId > 0 && player.prestigeId <= 53) {
    return player.prestigeId
  }
  const byName = badgeByName.value[player.playerName]
  if (typeof byName === 'number' && byName > 0) {
    return byName
  }
  return player.prestigeId || 0
}

const backUrl = computed(() => {
  const params = new URLSearchParams()
  const mode = String(route.query.mode || '').trim()
  const day = String(route.query.day || '').trim()
  if (mode) params.set('mode', mode)
  if (day) params.set('day', day)
  const q = params.toString()
  return q ? `/Records?${q}` : '/Records'
})

const selfTeamPlayers = computed(() => {
  const list: BattlePlayerView[] = []
  if (detail.value?.self) list.push(detail.value.self)
  if (detail.value?.ally) list.push(detail.value.ally)
  return list
})

const foeTeamPlayers = computed(() =>
  [...(detail.value?.targets || [])].sort((a, b) => a.playerSlot - b.playerSlot),
)

const totalH = computed(() => parsedPlayers.value.length * GROUP_HEIGHT)
const centerW = CONTAINER_WIDTH - LEFT_PANEL_WIDTH - 2
const gridWidth = computed(() => AVAILABLE_WIDTH / Math.max(Math.ceil(totalSeconds.value / 10), 1))

const minorGrids = computed(() => {
  const gw = gridWidth.value
  const count = Math.ceil(totalSeconds.value / 10)
  const list: Array<{ className: string; left: number; width: number }> = [
    { className: 'vis-odd', left: START_POSITION - gw, width: gw },
  ]
  for (let i = 0; i <= count; i++) {
    list.push({
      className: i % 2 === 0 ? 'vis-even' : 'vis-odd',
      left: START_POSITION + i * gw,
      width: gw,
    })
  }
  return list
})

const bottomLabels = computed(() => {
  const gw = gridWidth.value
  const count = Math.ceil(totalSeconds.value / 10)
  const list: Array<{ text: string; className: string; left: number; width: number; isMajor: boolean }> = []
  for (let i = 0; i <= count; i++) {
    const sec = i * 10
    const isMajor = i === 0
    list.push({
      text: formatClock(sec),
      className: isMajor ? 'vis-major vis-even' : `vis-minor ${i % 2 === 0 ? 'vis-even' : 'vis-odd'}`,
      left: START_POSITION + i * gw,
      width: gw,
      isMajor,
    })
  }
  return list
})

function px(v: number): string {
  return `${Number(v.toFixed(2))}px`
}

function formatClock(seconds: number): string {
  const m = Math.floor(seconds / 60)
  const s = seconds % 60
  return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`
}

function frameText(frame: number): string {
  return formatClock(Math.floor(frame / FRAMES_PER_SECOND))
}

function frameToX(frame: number): number {
  return START_POSITION + (frame / maxFrameTime.value) * AVAILABLE_WIDTH
}

function rangeStyle(start: number, end: number, topPx: number): string {
  const left = frameToX(start)
  const width = Math.max(frameToX(end) - left, 1)
  return `left:${px(left)};width:${px(width)};top:${topPx}px;`
}

function displayMsName(msId: number): string {
  const item = mobileSuits.value.find((x) => x.Id === msId)
  const name = pickLocalizedValue(item, locale.value)
  return !name || name === '-' || name === '?' ? `MS #${msId}` : name
}

function getMsCost(msId: number): number {
  return mobileSuits.value.find((x) => x.Id === msId)?.Cost ?? 2000
}

function burstLabel(burstType: number): string {
  if (burstType === 0) return 'Extend'
  if (burstType === 1) return 'Fighting'
  if (burstType === 2) return 'Shooting'
  return String(burstType)
}

function burstClass(burstType: number): string {
  if (burstType === 1) return 'fig'
  if (burstType === 2) return 'sho'
  return 'ext'
}

function rankBandClass(rank: number): string {
  if (rank === 1) return 'rank-band1'
  if (rank === 2) return 'rank-band2'
  if (rank === 3) return 'rank-band3'
  return ''
}

function intersectRanges(a: BurstRange[], b: BurstRange[]): TimeRange[] {
  const result: TimeRange[] = []
  for (const x of a) {
    for (const y of b) {
      const start = Math.max(x.start, y.start)
      const end = Math.min(x.end, y.end)
      if (start < end) result.push({ start, end })
    }
  }
  return result
}

function buildTimeline() {
  if (!detail.value) return
  const actions = detail.value.actions || []
  const maxLogFrame = actions.reduce((m, a) => Math.max(m, a.frameTime || 0), 0)
  maxFrameTime.value =
    maxLogFrame > 0 ? maxLogFrame : Math.max((detail.value.elapsedSeconds || 0) * FRAMES_PER_SECOND, 7200)
  totalSeconds.value = Math.max(Math.ceil(maxFrameTime.value / FRAMES_PER_SECOND), 10)

  const ordered: Array<{ player: BattlePlayerView; isSelfTeam: boolean }> = [
    ...selfTeamPlayers.value.map((p) => ({ player: p, isSelfTeam: true })),
    ...foeTeamPlayers.value.map((p) => ({ player: p, isSelfTeam: false })),
  ]

  const parsed: ParsedPlayer[] = ordered.map(({ player, isSelfTeam }) => {
    const pActions = actions
      .filter((a) => a.playerSlot === player.playerSlot)
      .sort((a, b) => a.frameTime - b.frameTime)

    const bClass = player.burstType === 1 ? 'exbst-f' : player.burstType === 2 ? 'exbst-s' : 'exbst-e'
    const exAvail: TimeRange[] = []
    const exBurst: BurstRange[] = []
    const ovActive: TimeRange[] = []
    const downed: number[] = []

    let burstStart: number | null = null
    let ovStart: number | null = null
    let availStart: number | null = null

    for (const act of pActions) {
      const ft = act.frameTime
      switch (act.actionType) {
        case 1:
          downed.push(ft)
          if (burstStart !== null) {
            exBurst.push({ start: burstStart, end: ft, burstClass: bClass })
            burstStart = null
          }
          if (ovStart !== null) {
            ovActive.push({ start: ovStart, end: ft })
            ovStart = null
          }
          break
        case 2:
          availStart = ft
          if (burstStart !== null) {
            exBurst.push({ start: burstStart, end: ft, burstClass: bClass })
            burstStart = null
          }
          break
        case 3:
          if (availStart !== null) {
            exAvail.push({ start: availStart, end: ft })
            availStart = null
          }
          if (burstStart !== null) {
            exBurst.push({ start: burstStart, end: ft, burstClass: bClass })
          }
          burstStart = ft
          break
        case 4:
          if (burstStart !== null) {
            exBurst.push({ start: burstStart, end: ft, burstClass: bClass })
            burstStart = null
          }
          break
        case 5:
          if (ovStart !== null) {
            ovActive.push({ start: ovStart, end: ft })
          }
          ovStart = ft
          break
        case 6:
          if (ovStart !== null) {
            ovActive.push({ start: ovStart, end: ft })
            ovStart = null
          }
          break
      }
    }

    if (burstStart !== null) exBurst.push({ start: burstStart, end: maxFrameTime.value, burstClass: bClass })
    if (ovStart !== null) ovActive.push({ start: ovStart, end: maxFrameTime.value })

    return {
      player,
      isSelfTeam,
      actions: pActions,
      exAvailableRanges: exAvail,
      exBurstRanges: exBurst,
      ovActiveRanges: ovActive,
      ovAvailableRanges: [],
      crossRanges: [],
      downedPoints: downed,
    }
  })

  for (const isSelf of [true, false]) {
    const team = parsed.filter((p) => p.isSelfTeam === isSelf)
    if (team.length >= 2) {
      const cross = intersectRanges(team[0].exBurstRanges, team[1].exBurstRanges)
      team[0].crossRanges.push(...cross)
      team[1].crossRanges.push(...cross)
    }

    const teamDowned = Array.from(new Set(team.flatMap((p) => p.downedPoints))).sort((a, b) => a - b)
    for (const member of team) {
      const ovStarts = member.actions
        .filter((a) => a.actionType === 5)
        .map((a) => a.frameTime)
        .sort((a, b) => a - b)
      for (const ovS of ovStarts) {
        let prevDown: number | null = null
        for (const d of teamDowned) {
          if (d < ovS) prevDown = d
          else break
        }
        if (prevDown !== null) {
          member.ovAvailableRanges.push({ start: prevDown, end: ovS })
        }
      }
    }
  }

  parsedPlayers.value = parsed
}

async function load() {
  loading.value = true
  error.value = null
  try {
    mobileSuits.value = (await catalog.load<MobileSuitCatalogItem[]>('mobileSuits').catch(() => [])) || []

    if (!auth.accessCode.trim()) {
      error.value = '请先登录卡片。'
      return
    }
    const card = await auth.loadCurrentCard(true)
    if (!card || !card.chipId) {
      error.value = '找不到卡片。'
      return
    }
    const id = Number(route.params.id)
    const [res, selfLevel, ranksRes] = await Promise.all([
      recordsApi.getBattleDetail<BattleDetailView>(auth.accessCode, card.chipId, id),
      customizeApi.getPlayerLevelProfile(auth.accessCode, card.chipId).catch(() => null),
      http
        .get<{ playerLevelRanks?: Array<{ userName: string; badgeId: number }> }>(
          '/ui/rank/player-level-rank/getPlayerLevelRanks',
        )
        .catch(() => null),
    ])
    selfBadgeId.value = selfLevel?.badgeId ?? 0
    const map: Record<string, number> = {}
    for (const r of ranksRes?.playerLevelRanks || []) {
      if (r.userName && r.badgeId > 0) map[r.userName] = r.badgeId
    }
    badgeByName.value = map
    detail.value = res?.data ?? null
    if (detail.value) {
      buildTimeline()
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch(() => route.params.id, load)
</script>

<template>
  <h2>
    <p class="header-title">
      <span class="category-icon2 result"></span>
      {{ t('s_results') }}
    </p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <div v-else-if="!detail" class="box">
    <h3><p>对局详情</p></h3>
    <ul><li class="item pa-m">找不到这场对局。</li></ul>
  </div>

  <template v-else>
    <div class="w90 mx-auto my-l">
      <div class="segment-box">
        <label class="tab_label" :class="{ active: activeTab === 0 }" @click="activeTab = 0">
          <span class="label">成员</span>
        </label>
        <label class="tab_label" :class="{ active: activeTab === 1 }" @click="activeTab = 1">
          <span class="label">对战经过</span>
        </label>
        <label class="tab_label" :class="{ active: activeTab === 2 }" @click="activeTab = 2">
          <span class="label">得分</span>
        </label>
      </div>
    </div>

    <!-- Tab 0: 成员 -->
    <template v-if="activeTab === 0">
      <div class="box">
        <h3><p class="col-stand fw-b">我方</p></h3>
        <ul>
          <li v-for="(player, idx) in selfTeamPlayers" :key="`self-${idx}`" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20">
                <img class="lazy item-icon-img" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" :alt="displayMsName(player.mobileSuitId)" />
                <span class="mastery" :class="getMasteryClass(player.mastery)"></span>
              </div>
              <div class="w80 mx-ss">
                <div class="ds-fx fx-va-c" style="justify-content: flex-start; gap: 6px">
                  <div class="ds-ib va-m" :class="getCostClass(getMsCost(player.mobileSuitId))"></div>
                  <p class="mb-ss fz-m fw-b ellipsis">{{ player.playerName }}</p>
                </div>
                <div class="prompt-area"><p class="fz-s ellipsis">{{ displayMsName(player.mobileSuitId) }}</p></div>
                <div class="ds-fx fx-va-c mt-ss" style="justify-content: flex-start; gap: 8px">
                  <span class="burst-img va-m" :class="burstClass(player.burstType)"></span>
                  <div class="w25">
                    <OfficialPlayerLevel :player-level-id="Math.max(1, player.levelId)" :badge-id="resolvePlayerBadge(player)" extra-class="mb-ss" />
                  </div>
                </div>
              </div>
            </div>
          </li>
        </ul>
      </div>

      <div class="box">
        <h3><p class="col-stand fw-b">敌方</p></h3>
        <ul>
          <li v-for="(player, idx) in foeTeamPlayers" :key="`foe-${idx}`" class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w20">
                <img class="lazy item-icon-img" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" :alt="displayMsName(player.mobileSuitId)" />
                <span class="mastery" :class="getMasteryClass(player.mastery)"></span>
              </div>
              <div class="w80 mx-ss">
                <div class="ds-fx fx-va-c" style="justify-content: flex-start; gap: 6px">
                  <div class="ds-ib va-m" :class="getCostClass(getMsCost(player.mobileSuitId))"></div>
                  <p class="mb-ss fz-m fw-b ellipsis">{{ player.playerName }}</p>
                </div>
                <div class="prompt-area"><p class="fz-s ellipsis">{{ displayMsName(player.mobileSuitId) }}</p></div>
                <div class="ds-fx fx-va-c mt-ss" style="justify-content: flex-start; gap: 8px">
                  <span class="burst-img va-m" :class="burstClass(player.burstType)"></span>
                  <div class="w25">
                    <OfficialPlayerLevel :player-level-id="Math.max(1, player.levelId)" :badge-id="resolvePlayerBadge(player)" extra-class="mb-ss" />
                  </div>
                </div>
              </div>
            </div>
          </li>
        </ul>
      </div>
    </template>

    <!-- Tab 1: 对战经过 -->
    <div v-else-if="activeTab === 1" class="box">
      <ul>
        <li v-if="parsedPlayers.length === 0 || !detail.actions?.length" class="item pa-m">
          <p class="official-stat-note">这场对局没有行动日志。</p>
        </li>
        <template v-else>
          <li class="item pa-m" style="overflow-x: auto">
            <div id="visualization" :style="`min-width:${CONTAINER_WIDTH}px;`">
              <div class="vis-timeline vis-bottom" :style="`visibility:visible;height:${totalH}px;`">
                <div class="vis-panel vis-background" :style="`height:${totalH}px;width:${CONTAINER_WIDTH}px;left:0px;top:0px;`"></div>

                <div
                  class="vis-panel vis-background vis-vertical"
                  :style="`height:${totalH}px;width:${CONTAINER_WIDTH - LEFT_PANEL_WIDTH}px;left:${LEFT_PANEL_WIDTH}px;top:0px;`"
                >
                  <div class="vis-axis" :style="`top:${totalH + 2}px;left:0px;`">
                    <div v-for="(_, i) in parsedPlayers" :key="`axis-${i}`" class="vis-group"></div>
                  </div>
                  <div class="vis-time-axis vis-background">
                    <div
                      v-for="(g, idx) in minorGrids"
                      :key="`grid-${idx}`"
                      class="vis-grid vis-vertical vis-minor"
                      :class="g.className"
                      :style="`top:-2px;height:${totalH - 12}px;left:${px(g.left)};width:${px(g.width)};`"
                    ></div>
                  </div>
                  <div class="vis-custom-time game-start" title="START (00:00)" :style="`position:absolute;top:0px;height:100%;left:${px(START_POSITION)};`">
                    <div style="position: relative; top: 0px; left: -10px; height: 100%; width: 20px"></div>
                  </div>
                  <div
                    class="vis-custom-time game-over"
                    :title="`END (${formatClock(totalSeconds)})`"
                    :style="`position:absolute;top:0px;height:100%;left:${px(END_POSITION)};`"
                  >
                    <div style="position: relative; top: 0px; left: -10px; height: 100%; width: 20px"></div>
                  </div>
                </div>

                <div class="vis-panel vis-background vis-horizontal" :style="`height:${totalH + 4}px;width:${CONTAINER_WIDTH}px;left:0px;top:-2px;`"></div>

                <div class="vis-panel vis-center" :style="`height:${totalH + 4}px;width:${centerW}px;left:${LEFT_PANEL_WIDTH - 2}px;top:-2px;`">
                  <div class="vis-content" style="left: 0px; top: 0px">
                    <div class="vis-itemset">
                      <div class="vis-background">
                        <div v-for="(_, i) in parsedPlayers" :key="`bg-${i}`" class="vis-group" :style="`height:${GROUP_HEIGHT}px;`"></div>
                      </div>
                      <div class="vis-foreground">
                        <div v-for="(p, pi) in parsedPlayers" :key="`fg-${pi}`" class="vis-group" :style="`height:${GROUP_HEIGHT}px;`">
                          <div
                            v-for="(r, ri) in p.exAvailableRanges"
                            :key="`exa-${ri}`"
                            class="vis-item vis-range ex vis-readonly"
                            :style="rangeStyle(r.start, r.end, 42)"
                            :title="`${p.player.playerName} · EX觉醒可使用 ${frameText(r.start)}~${frameText(r.end)}`"
                          >
                            <div class="vis-item-overflow"><div class="vis-item-content"></div></div>
                          </div>
                          <div
                            v-for="(r, ri) in p.exBurstRanges"
                            :key="`exb-${ri}`"
                            class="vis-item vis-range vis-readonly"
                            :class="r.burstClass"
                            :style="rangeStyle(r.start, r.end, 42)"
                            :title="`${p.player.playerName} · ${burstLabel(p.player.burstType)}觉醒 ${frameText(r.start)}~${frameText(r.end)}`"
                          >
                            <div class="vis-item-overflow"><div class="vis-item-content"></div></div>
                          </div>
                          <div
                            v-for="(r, ri) in p.ovAvailableRanges"
                            :key="`ova-${ri}`"
                            class="vis-item vis-range ov vis-readonly"
                            :style="rangeStyle(r.start, r.end, 42)"
                            :title="`${p.player.playerName} · EX OVER LIMIT 可触发 ${frameText(r.start)}~${frameText(r.end)}`"
                          >
                            <div class="vis-item-overflow"><div class="vis-item-content"></div></div>
                          </div>
                          <div
                            v-for="(r, ri) in p.ovActiveRanges"
                            :key="`ovb-${ri}`"
                            class="vis-item vis-range exbst-ov vis-readonly"
                            :style="rangeStyle(r.start, r.end, 42)"
                            :title="`${p.player.playerName} · EX OVER LIMIT 生效 ${frameText(r.start)}~${frameText(r.end)}`"
                          >
                            <div class="vis-item-overflow"><div class="vis-item-content"></div></div>
                          </div>
                          <div
                            v-for="(r, ri) in p.crossRanges"
                            :key="`xb-${ri}`"
                            class="vis-item vis-range xb vis-readonly"
                            :style="rangeStyle(r.start, r.end, 35)"
                            :title="`EX觉醒交叉 ${frameText(r.start)}~${frameText(r.end)}`"
                          >
                            <div class="vis-item-overflow"><div class="vis-item-content"></div></div>
                          </div>
                          <div
                            v-for="(pt, pti) in p.downedPoints"
                            :key="`dn-${pti}`"
                            class="vis-item vis-point vis-readonly"
                            :style="`left:${px(frameToX(pt))};top:40px;`"
                            :title="`${p.player.playerName} · 被击坠 ${frameText(pt)}`"
                          >
                            <div class="vis-item-content" style="margin-left: 0px"></div>
                            <div class="vis-item vis-dot vis-readonly" style="top: 1px; left: 0px"></div>
                          </div>
                        </div>
                      </div>
                    </div>
                  </div>
                </div>

                <div class="vis-panel vis-left" :style="`height:${totalH + 4}px;left:0px;top:-2px;`">
                  <div class="vis-content" style="left: 0px; top: 0px">
                    <div class="vis-labelset">
                      <div v-for="(p, pi) in parsedPlayers" :key="`lbl-${pi}`" class="vis-label" :style="`height:${GROUP_HEIGHT}px;`" :title="p.player.playerName">
                        <div class="vis-inner">
                          <img :src="`/images/ms/icon/${p.player.mobileSuitId}_0.webp`" class="item-icon-img" :alt="p.player.playerName" />
                        </div>
                      </div>
                    </div>
                  </div>
                </div>

                <div class="vis-panel vis-bottom" :style="`width:${centerW}px;left:${LEFT_PANEL_WIDTH - 2}px;top:${totalH}px;`">
                  <div class="vis-time-axis vis-foreground" style="height: 28px">
                    <div
                      v-for="(lbl, li) in bottomLabels"
                      :key="`bl-${li}`"
                      class="vis-text"
                      :class="lbl.className"
                      :style="`top:${lbl.isMajor ? 14 : 0}px;left:${px(lbl.left)};width:${px(lbl.width)};`"
                    >
                      {{ lbl.text }}
                    </div>
                  </div>
                </div>
              </div>
            </div>

            <div>
              <p class="tag-name fz-ss mb-s">我方</p>
              <p class="tag-name fz-ss">敌方</p>
            </div>
          </li>

          <li class="item pa-m">
            <div class="ds-fx fx-wrap pa-ss">
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 ex ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">EX觉醒可使用区域</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 exbst-f ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">Fighting觉醒发动中</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 exbst-s ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">Shooting觉醒发动中</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 exbst-e ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">Extend觉醒发动中</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 ov ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">EX OVER LIMIT 可触发区域</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss"><span class="w20 exbst-ov ma-0 pos-rel"></span><p class="w80 fz-ss ml-s">EX OVER LIMIT 生效区域</p></div>
              <div class="ds-fx fx-va-c fx-hz-s pa-ss pb-l"><span class="w20 xb pos-rel"></span><p class="w80 fz-ss ml-s pt-s">EX觉醒交叉区域</p></div>
              <div class="ds-fx fx-va-c fx-hz-s ml-s mr-ll px-s py-s">
                <span class="w10 vis-item vis-dot ml-l"></span>
                <div class="w15"></div>
                <p class="w100 fz-ss ml-l">被击坠</p>
              </div>
            </div>
          </li>
        </template>
      </ul>
    </div>

    <!-- Tab 2: 得分 -->
    <template v-else>
      <div class="box">
        <h3><p class="col-stand fw-b">我方</p></h3>
        <ul>
          <li v-for="(player, idx) in selfTeamPlayers" :key="`ss-${idx}`" class="item" :class="rankBandClass(player.scoreRank)">
            <div class="pa-m ds-fx fx-va-c">
              <div class="w20 icom-ranking-wrap">
                <img class="lazy item-icon-img" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" :alt="displayMsName(player.mobileSuitId)" />
                <img v-if="player.scoreRank === 1" class="lazy ranking-img" src="/images/ui/rank1.png" alt="1st" />
                <img v-else-if="player.scoreRank === 2" class="lazy ranking-img" src="/images/ui/rank2.png" alt="2nd" />
                <img v-else-if="player.scoreRank === 3" class="lazy ranking-img" src="/images/ui/rank3.png" alt="3rd" />
                <span v-else-if="player.scoreRank === 4" class="ranking0 ta-r fz-xl fw-b italic">4<span class="fz-s">th</span></span>
                <span v-else-if="player.cardId === 0" class="ranking0 ta-r fz-xl fw-b italic"><span class="fz-m">外服/CPU</span></span>
                <span v-else class="ranking0 ta-r fz-xl fw-b italic"><span class="fz-m">外服玩家</span></span>
              </div>
              <div class="w80 ds-fx mx-ss">
                <div class="w45 pr-ss">
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">得分</dt><dd class="w65">{{ player.score }}<span class="col-sub fz-ss fw-n">pt</span></dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">击坠</dt><dd class="w65 pr-m">{{ player.killNum }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">被击坠</dt><dd class="w65 pr-m">{{ player.downNum }}</dd></dl>
                </div>
                <div class="w55">
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss">输出伤害</dt><dd class="w45">{{ player.givenDamage }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss">承受伤害</dt><dd class="w45">{{ player.takenDamage }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss lh-1">EX爆发伤害</dt><dd class="w45">{{ player.totalExBurstDamage }}</dd></dl>
                </div>
              </div>
            </div>
          </li>
        </ul>
      </div>

      <div class="box">
        <h3><p class="col-stand fw-b">敌方</p></h3>
        <ul>
          <li v-for="(player, idx) in foeTeamPlayers" :key="`fs-${idx}`" class="item" :class="rankBandClass(player.scoreRank)">
            <div class="pa-m ds-fx fx-va-c">
              <div class="w20 icom-ranking-wrap">
                <img class="lazy item-icon-img" :src="`/images/ms/icon/${player.mobileSuitId}_0.webp`" :alt="displayMsName(player.mobileSuitId)" />
                <img v-if="player.scoreRank === 1" class="lazy ranking-img" src="/images/ui/rank1.png" alt="1st" />
                <img v-else-if="player.scoreRank === 2" class="lazy ranking-img" src="/images/ui/rank2.png" alt="2nd" />
                <img v-else-if="player.scoreRank === 3" class="lazy ranking-img" src="/images/ui/rank3.png" alt="3rd" />
                <span v-else-if="player.scoreRank === 4" class="ranking0 ta-r fz-xl fw-b italic">4<span class="fz-s">th</span></span>
                <span v-else-if="player.cardId === 0" class="ranking0 ta-r fz-xl fw-b italic"><span class="fz-m">外服/CPU</span></span>
                <span v-else class="ranking0 ta-r fz-xl fw-b italic"><span class="fz-m">外服玩家</span></span>
              </div>
              <div class="w80 ds-fx mx-ss">
                <div class="w45 pr-ss">
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">得分</dt><dd class="w65">{{ player.score }}<span class="col-sub fz-ss fw-n">pt</span></dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">击坠</dt><dd class="w65 pr-m">{{ player.killNum }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w35 col-sub fz-ss">被击坠</dt><dd class="w65 pr-m">{{ player.downNum }}</dd></dl>
                </div>
                <div class="w55">
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss">输出伤害</dt><dd class="w45">{{ player.givenDamage }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss">承受伤害</dt><dd class="w45">{{ player.takenDamage }}</dd></dl>
                  <dl class="ds-fx fx-va-c ta-r"><dt class="w55 col-sub fz-ss lh-1">EX爆发伤害</dt><dd class="w45">{{ player.totalExBurstDamage }}</dd></dl>
                </div>
              </div>
            </div>
          </li>
        </ul>
      </div>
    </template>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink :to="backUrl" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
