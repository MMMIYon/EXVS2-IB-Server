<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import DonutChart from './DonutChart.vue'
import type { BattleRecordStats } from '@/utils/battleRecordStats'

const props = withDefaults(
  defineProps<{
    stats: BattleRecordStats
    title: string
    showCostChart?: boolean
  }>(),
  { showCostChart: true },
)

const { t } = useI18n()

const COST_LABELS = ['1500', '2000', '2500', '3000']
const COST_COLORS = ['#8ed400', '#2f8fff', '#ff8900', '#f7003a']
const BURST_LABELS = ['E', 'F', 'S']
const BURST_COLORS = ['#8ed400', '#f7003a', '#2f8fff']
const MODE_COLORS = ['#4f81bd', '#c0504d']

const modeLabels = computed(() => [t('battle_records_solo'), t('battle_records_team')])
const burstTitles = computed(() => [
  t('battle_records_burst_extend'),
  t('battle_records_burst_fighting'),
  t('battle_records_burst_shooting'),
])

const modeRows = computed(() => [
  { label: t('battle_records_solo'), line: props.stats.solo },
  { label: t('battle_records_team'), line: props.stats.team },
])

const periodRows = computed(() => [
  { label: t('battle_records_today'), line: props.stats.today },
  { label: t('battle_records_week'), line: props.stats.week },
  { label: t('battle_records_month'), line: props.stats.month },
])

const detailRows = computed(() => [
  { label: t('battle_records_stat_enemy_defeated'), value: props.stats.enemyDefeated, unit: t('battle_records_unit_machine') },
  { label: t('battle_records_stat_enemy_lost'), value: props.stats.enemyLost, unit: t('battle_records_unit_machine') },
  { label: t('battle_records_stat_no_damage'), value: props.stats.noDamageBattle, unit: t('battle_records_unit_times') },
  { label: t('battle_records_stat_all_destroy'), value: props.stats.allDestroyBattle, unit: t('battle_records_unit_times') },
  { label: t('battle_records_stat_perfect'), value: props.stats.perfectBattle, unit: t('battle_records_unit_times') },
  { label: t('battle_records_stat_ten_wins'), value: props.stats.tenConsecutiveWin, unit: t('battle_records_unit_times') },
])

function formatPercent(values: number[], idx: number): string {
  const val = values[idx] ?? 0
  return `${val.toFixed(1)}%`
}
</script>

<template>
  <div class="box">
    <h3>
      <p class="col-stand fw-b">{{ props.title }}</p>
    </h3>
    <ul>
      <li class="item pa-m">
        <div class="official-scoretot">
          <p class="official-scoretot-item">
            <span class="official-scoretot-num">{{ props.stats.total.battle }}</span>
            <span class="official-scoretot-unit">{{ t('battle_records_unit_battle') }}</span>
          </p>
          <p class="official-scoretot-item">
            <span class="official-scoretot-num">{{ props.stats.total.win }}</span>
            <span class="official-scoretot-unit">{{ t('battle_records_unit_win') }}</span>
          </p>
          <p class="official-scoretot-item">
            <span class="official-scoretot-num">{{ props.stats.total.winRate.toFixed(2) }}</span>
            <span class="official-scoretot-unit">{{ t('battle_records_unit_rate') }}</span>
          </p>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item pa-m">
        <dl v-for="row in modeRows" :key="row.label" class="official-statline">
          <dt>{{ row.label }}</dt>
          <dd>
            <span class="official-statline-cell">
              {{ row.line.battle }}<span class="official-statline-unit">{{ t('battle_records_unit_battle') }}</span>
            </span>
            <span class="official-statline-cell">
              {{ row.line.win }}<span class="official-statline-unit">{{ t('battle_records_unit_win') }}</span>
            </span>
            <span class="official-statline-cell">
              {{ row.line.winRate.toFixed(2) }}<span class="official-statline-unit">{{ t('battle_records_unit_rate') }}</span>
            </span>
          </dd>
        </dl>
      </li>
      <li class="item pa-m">
        <dl v-for="row in periodRows" :key="row.label" class="official-statline">
          <dt>{{ row.label }}</dt>
          <dd>
            <span class="official-statline-cell">
              {{ row.line.battle }}<span class="official-statline-unit">{{ t('battle_records_unit_battle') }}</span>
            </span>
            <span class="official-statline-cell">
              {{ row.line.win }}<span class="official-statline-unit">{{ t('battle_records_unit_win') }}</span>
            </span>
            <span class="official-statline-cell">
              {{ row.line.winRate.toFixed(2) }}<span class="official-statline-unit">{{ t('battle_records_unit_rate') }}</span>
            </span>
          </dd>
        </dl>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul class="official-pie-grid" :class="{ 'official-pie-grid-2': !props.showCostChart }">
      <li v-if="props.showCostChart" class="official-pie-cell">
        <DonutChart :values="props.stats.costUsage" :colors="COST_COLORS" />
        <p class="official-pie-title">{{ t('battle_records_pie_cost') }}</p>
        <ul class="official-pie-legend">
          <li v-for="(label, idx) in COST_LABELS" :key="label">
            <span class="official-pie-dot" :style="{ background: COST_COLORS[idx] }"></span>
            <span>{{ label }}</span>
            <span class="official-pie-percent">{{ formatPercent(props.stats.costUsage, idx) }}</span>
          </li>
        </ul>
      </li>

      <li class="official-pie-cell">
        <DonutChart :values="props.stats.burstUsage" :colors="BURST_COLORS" />
        <p class="official-pie-title">{{ t('battle_records_pie_burst') }}</p>
        <ul class="official-pie-legend">
          <li v-for="(label, idx) in BURST_LABELS" :key="label" :title="burstTitles[idx]">
            <span class="official-pie-dot" :style="{ background: BURST_COLORS[idx] }"></span>
            <span>{{ label }}</span>
            <span class="official-pie-percent">{{ formatPercent(props.stats.burstUsage, idx) }}</span>
          </li>
        </ul>
      </li>

      <li class="official-pie-cell">
        <DonutChart :values="props.stats.soloTeamUsage" :colors="MODE_COLORS" />
        <p class="official-pie-title">{{ t('battle_records_pie_mode') }}</p>
        <ul class="official-pie-legend">
          <li v-for="(label, idx) in modeLabels" :key="label">
            <span class="official-pie-dot" :style="{ background: MODE_COLORS[idx] }"></span>
            <span>{{ label }}</span>
            <span class="official-pie-percent">{{ formatPercent(props.stats.soloTeamUsage, idx) }}</span>
          </li>
        </ul>
      </li>
    </ul>
    <p v-if="props.stats.distributionApproximate" class="official-stat-note">
      {{ t('battle_records_approx_note') }}
    </p>
  </div>

  <div class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('battle_records_detail_title') }}</p>
    </h3>
    <ul>
      <li class="item pa-m">
        <dl v-for="row in detailRows" :key="row.label" class="official-detailline">
          <dt>{{ row.label }}</dt>
          <dd>
            {{ row.value }}<span class="official-detailline-unit">{{ row.unit }}</span>
          </dd>
        </dl>
      </li>
    </ul>
    <p v-if="props.stats.detailPartial" class="official-stat-note">
      {{ t('battle_records_partial_note') }}
    </p>
  </div>
</template>
