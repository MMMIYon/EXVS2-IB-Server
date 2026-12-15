<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { recordsApi } from '@/api/records'
import { useAuthStore } from '@/stores/auth'

interface RouteRecordView {
  difficulty: number
  hasRecord?: boolean
  playNum: number
  clearNum: number
  totalClearScore: number
  totalClearTime: number
  normalWinNum: number
  eliteWinNum: number
  bossWinNum: number
  clearScore1: number
  clearScore2: number
  clearScore3: number
  clearTime1: number
  clearTime2: number
  clearTime3: number
}

interface RouteRecordResult {
  difficultyCount: number
  records: RouteRecordView[]
}

const { t } = useI18n()
const auth = useAuthStore()

const loading = ref(true)
const error = ref<string | null>(null)
const chipId = ref('')
const data = ref<RouteRecordResult | null>(null)
const selectedDifficulty = ref(1)

const current = computed<RouteRecordView>(() => {
  return (
    data.value?.records?.find((r) => r.difficulty === selectedDifficulty.value) ?? {
      difficulty: selectedDifficulty.value,
      playNum: 0,
      clearNum: 0,
      totalClearScore: 0,
      totalClearTime: 0,
      normalWinNum: 0,
      eliteWinNum: 0,
      bossWinNum: 0,
      clearScore1: 0,
      clearScore2: 0,
      clearScore3: 0,
      clearTime1: 0,
      clearTime2: 0,
      clearTime3: 0,
    }
  )
})

const totalNormalWin = computed(() => data.value?.records?.reduce((s, r) => s + (r.normalWinNum || 0), 0) ?? 0)
const totalEliteWin = computed(() => data.value?.records?.reduce((s, r) => s + (r.eliteWinNum || 0), 0) ?? 0)
const totalBossWin = computed(() => data.value?.records?.reduce((s, r) => s + (r.bossWinNum || 0), 0) ?? 0)

function fmtNum(val: number): string {
  return val ? val.toLocaleString() : '—'
}

function fmtDuration(seconds: number): string {
  if (!seconds) return '—'
  return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`
}

function scoreOf(stage: number): number {
  if (stage === 1) return current.value.clearScore1
  if (stage === 2) return current.value.clearScore2
  if (stage === 3) return current.value.clearScore3
  return 0
}

function timeOf(stage: number): number {
  if (stage === 1) return current.value.clearTime1
  if (stage === 2) return current.value.clearTime2
  if (stage === 3) return current.value.clearTime3
  return 0
}

onMounted(async () => {
  try {
    if (!auth.accessCode.trim()) {
      error.value = '请先登录卡片。'
      return
    }
    const card = await auth.loadCurrentCard(true)
    if (!card || !card.chipId) {
      error.value = '找不到卡片。'
      return
    }
    chipId.value = card.chipId
    const res = await recordsApi.getRouteRecord<RouteRecordResult>(auth.accessCode, card.chipId)
    data.value = res?.data ?? null
    if (data.value?.records?.length) {
      const latest = [...data.value.records].reverse().find((r) => r.hasRecord)
      if (latest) selectedDifficulty.value = latest.difficulty
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon route"></span>{{ t('results_route_battle') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <div v-else-if="!data" class="box">
    <h3><p class="col-stand fw-b">{{ t('results_route_battle') }}</p></h3>
    <ul><li class="item pa-m">还没有路线战记录。</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('route_record_title') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <dl class="official-detailline"><dt>{{ t('route_record_normal_win') }}</dt><dd>{{ fmtNum(totalNormalWin) }}</dd></dl>
          <dl class="official-detailline"><dt>{{ t('route_record_elite_win') }}</dt><dd>{{ fmtNum(totalEliteWin) }}</dd></dl>
          <dl class="official-detailline"><dt>{{ t('route_record_boss_win') }}</dt><dd>{{ fmtNum(totalBossWin) }}</dd></dl>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('route_record_recent') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box">
            <select v-model.number="selectedDifficulty">
              <option v-for="i in data.difficultyCount" :key="i" :value="i">{{ '★'.repeat(i) }}</option>
            </select>
          </div>
        </li>

        <li class="item pa-m">
          <div class="ds-fx">
            <div class="w50 pr-s">
              <dl class="official-detailline"><dt>{{ t('route_record_play_num') }}</dt><dd>{{ fmtNum(current.playNum) }}</dd></dl>
            </div>
            <div class="w50 pl-s">
              <dl class="official-detailline"><dt>{{ t('route_record_clear_num') }}</dt><dd>{{ fmtNum(current.clearNum) }}</dd></dl>
            </div>
          </div>
          <div class="ds-fx mt-m">
            <div class="w50 pr-s">
              <dl class="official-detailline"><dt>{{ t('route_record_total_score') }}</dt><dd>{{ fmtNum(current.totalClearScore) }}</dd></dl>
            </div>
            <div class="w50 pl-s">
              <dl class="official-detailline"><dt>{{ t('route_record_total_time') }}</dt><dd>{{ fmtDuration(current.totalClearTime) }}</dd></dl>
            </div>
          </div>
        </li>

        <li v-for="stage in [1, 2, 3]" :key="stage" class="item pa-m">
          <p class="fw-b">{{ t('route_record_stage', [stage]) }}</p>
          <div class="ds-fx mt-ss">
            <div class="w50 pr-s">
              <dl class="official-detailline"><dt>{{ t('route_record_score') }}</dt><dd>{{ fmtNum(scoreOf(stage)) }}</dd></dl>
            </div>
            <div class="w50 pl-s">
              <dl class="official-detailline"><dt>{{ t('route_record_time') }}</dt><dd>{{ fmtDuration(timeOf(stage)) }}</dd></dl>
            </div>
          </div>
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink :to="`/Cards/ViewDetail/${encodeURIComponent(chipId)}`" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
