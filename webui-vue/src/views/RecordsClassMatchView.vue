<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { recordsApi, type ClassRecordView } from '@/api/records'
import { useAuthStore } from '@/stores/auth'
import { classPlateImage } from '@/utils/battleRecordStats'

const { t } = useI18n()
const auth = useAuthStore()

const loading = ref(true)
const error = ref<string | null>(null)
const team = ref(false)
const record = ref<ClassRecordView | null>(null)
const chipId = ref('')

async function loadRecord() {
  loading.value = true
  try {
    const side = team.value ? 'team' : 'solo'
    const res = await recordsApi.getClassRecord(auth.accessCode, chipId.value, side)
    record.value = res?.success ? (res.data ?? null) : null
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

async function switchSide(isTeam: boolean) {
  if (team.value === isTeam) return
  team.value = isTeam
  await loadRecord()
}

onMounted(async () => {
  if (!auth.accessCode.trim()) {
    error.value = '请先登录卡片。'
    loading.value = false
    return
  }

  const card = await auth.loadCurrentCard(true)
  if (!card || !card.chipId) {
    error.value = '找不到卡片。'
    loading.value = false
    return
  }

  chipId.value = card.chipId
  await loadRecord()
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon ranking"></span>{{ t('results_classmatch_history') }}</p>
  </h2>

  <div v-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <template v-else>
    <div class="box ta-c">
      <h3>
        <p class="col-stand fw-b">{{ t('results_classmatch_history') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="record-battle-row">
            <button type="button" class="btn-base thin" :class="{ strong: !team }" @click="switchSide(false)">
              {{ t('battle_records_solo') }}
            </button>
            <button type="button" class="btn-base thin" :class="{ strong: team }" @click="switchSide(true)">
              {{ t('battle_records_team') }}
            </button>
          </div>
        </li>

        <li v-if="loading" class="item pa-m">Loading...</li>
        <li v-else-if="!record" class="item pa-m">
          <p>{{ t('results_classmatch_empty') }}</p>
        </li>
        <template v-else>
          <li class="item pa-m">
            <div class="official-classplate-row">
              <div class="official-classplate">
                <p class="official-classplate-label">
                  {{ team ? t('battle_records_team') : t('battle_records_solo') }}
                </p>
                <div class="official-classplate-img">
                  <img :src="classPlateImage(record.classId, record.grade, team)" alt="" />
                </div>
                <p class="official-classplate-rate">
                  {{ t('battle_records_rate') }}
                  <span>{{ Math.round(record.rate) }}</span>
                </p>
              </div>
            </div>
          </li>

          <li class="item pa-m">
            <p class="fw-b fz-s">{{ t('results_classmatch_recent') }}</p>
            <p v-if="!record.daily?.length" class="official-stat-note fz-xs">{{ t('results_classmatch_no_daily') }}</p>
            <p v-for="day in record.daily" :key="day.date" class="fz-xs">
              {{ day.date }} ·
              <span class="record-win">{{ day.wins }}{{ t('battle_records_unit_win') }}</span> /
              <span class="record-lose">{{ day.loses }}{{ t('results_unit_lose') }}</span>
              · {{ day.battles }}{{ t('results_unit_battles') }}
            </p>
          </li>
        </template>

        <li class="item">
          <RouterLink to="/Records?mode=classmatch" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_classmatch_battle_history') }}</p>
          </RouterLink>
        </li>
      </ul>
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
</template>
