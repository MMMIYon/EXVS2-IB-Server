<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { recordsApi, type BattleDayView, type BattleHistorySummary } from '@/api/records'
import BattleRecordCards from '@/components/BattleRecordCards.vue'
import SnowPager from '@/components/SnowPager.vue'
import { useAuthStore } from '@/stores/auth'
import { formatRate } from '@/utils/gameFormat'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const DAY_PAGE_SIZE = 20

const loading = ref(true)
const error = ref<string | null>(null)
const chipId = ref('')
const days = ref<BattleDayView[]>([])
const daySummaries = ref<BattleHistorySummary[]>([])
const selectedDate = ref<string | null>(null)
const dayPage = ref(1)

const filterMode = computed(() => {
  const m = String(route.query.mode || '').trim().toLowerCase()
  return m || null
})

const queryDay = computed(() => {
  const d = String(route.query.day || '').trim()
  return d || null
})

const title = computed(() => {
  if (filterMode.value === 'classmatch') return t('results_classmatch_battle_history')
  if (filterMode.value === 'offline') return t('results_offline_history')
  return t('results_battle_history')
})

const dayPageCount = computed(() => Math.max(1, Math.ceil(days.value.length / DAY_PAGE_SIZE)))
const dayPageItems = computed(() => days.value.slice((dayPage.value - 1) * DAY_PAGE_SIZE, dayPage.value * DAY_PAGE_SIZE))

function dateText(d: string): string {
  return d.replace(/-/g, '/')
}

async function openDay(date: string) {
  try {
    const list = (await recordsApi.getRecentBattleHistories(auth.accessCode, chipId.value, date)) || []
    if (filterMode.value === 'classmatch') {
      daySummaries.value = list.filter((x) => (x.battleMode || '').toLowerCase().startsWith('classmatch'))
    } else if (filterMode.value === 'offline') {
      daySummaries.value = list.filter((x) => (x.battleMode || '').toLowerCase().startsWith('offline'))
    } else {
      daySummaries.value = list
    }
    selectedDate.value = date
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  }
}

function backToDays() {
  selectedDate.value = null
  daySummaries.value = []
}

async function load() {
  loading.value = true
  error.value = null
  selectedDate.value = null
  dayPage.value = 1

  if (!auth.accessCode.trim()) {
    loading.value = false
    await router.replace('/SingularCardLogin')
    return
  }

  try {
    const card = await auth.loadCurrentCard(true)
    if (!card || !card.chipId) {
      error.value = '找不到卡片。'
      return
    }
    chipId.value = card.chipId
    const res = await recordsApi.getBattleDays(auth.accessCode, chipId.value, filterMode.value)
    days.value = res?.data ?? []
    if (queryDay.value) {
      await openDay(queryDay.value)
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch([filterMode, queryDay], load)
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <template v-else>
    <h2>
      <p class="header-title"><span class="category-icon result"></span>{{ t('s_results') }}</p>
    </h2>

    <template v-if="!selectedDate">
      <div class="box ta-c">
        <h3>
          <p class="col-stand fw-b">{{ title }}</p>
        </h3>
        <ul>
          <li v-if="days.length === 0" class="item pa-m">
            <p>{{ t('results_no_history') }}</p>
          </li>
          <li v-for="day in dayPageItems" :key="day.date" class="item">
            <a href="#" class="right-arrow" @click.prevent="openDay(day.date)">
              <p class="datetime fz-xs">{{ dateText(day.date) }}</p>
              <p class="fz-l fw-b">
                <span class="mr-s">{{ day.battles }}<span class="fz-s fw-n col-sub">{{ t('battle_records_unit_battle') }}</span></span>
                <span class="mr-s">{{ day.wins }}<span class="fz-s fw-n col-sub">{{ t('battle_records_unit_win') }}</span></span>
                <span>{{ formatRate(day.wins, day.battles, 1) }}<span class="fz-s fw-n col-sub">{{ t('battle_records_unit_rate') }}</span></span>
              </p>
            </a>
          </li>
        </ul>
        <SnowPager v-model:page="dayPage" :page-count="dayPageCount" />
      </div>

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

    <div v-else class="box">
      <h3>
        <p class="col-stand fw-b">{{ title }} - {{ dateText(selectedDate) }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <p v-if="daySummaries.length === 0" class="official-stat-note">{{ t('results_no_history') }}</p>
          <BattleRecordCards v-else :summaries="daySummaries" :mode="filterMode" :day="selectedDate" />
        </li>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="backToDays">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>
</template>
