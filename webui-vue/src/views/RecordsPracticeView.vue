<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { recordsApi } from '@/api/records'
import { useAuthStore } from '@/stores/auth'

interface PracticeSceneView {
  sceneSeq: number
  bestScore: number
}

interface PracticeCourseView {
  totalHighScore: number
  clearCount: number
  allSClearCount: number
  scenes: PracticeSceneView[]
}

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()

const loading = ref(true)
const error = ref<string | null>(null)
const chipId = ref('')
const course = ref<PracticeCourseView>({
  totalHighScore: 0,
  clearCount: 0,
  allSClearCount: 0,
  scenes: [],
})

const sceneSeqs = computed(() => {
  const set = new Set<number>([1, 2, 3, 4, 5, 6])
  for (const s of course.value.scenes || []) {
    set.add(s.sceneSeq)
  }
  return Array.from(set).sort((a, b) => a - b)
})

function scoreFor(seq: number): number {
  return course.value.scenes?.find((s) => s.sceneSeq === seq)?.bestScore ?? 0
}

onMounted(async () => {
  try {
    if (!auth.accessCode.trim()) {
      await router.replace('/SingularCardLogin')
      return
    }
    const card = await auth.loadCurrentCard(true)
    if (!card || !card.chipId) {
      error.value = '找不到卡片。'
      return
    }
    chipId.value = card.chipId
    const res = await recordsApi.getPracticeRecord<PracticeCourseView>(auth.accessCode, card.chipId)
    if (res?.data) {
      course.value = {
        totalHighScore: res.data.totalHighScore ?? 0,
        clearCount: res.data.clearCount ?? 0,
        allSClearCount: res.data.allSClearCount ?? 0,
        scenes: res.data.scenes ?? [],
      }
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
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
      <p class="header-title"><span class="category-icon training"></span>{{ t('results_practice_course') }}</p>
    </h2>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('results_practice_mode_title') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <div class="w50 pa-s ta-l">
              <p class="col-sub fz-s">{{ t('results_practice_total_high') }}</p>
              <div class="ta-r fz-ll fw-b mb-ss">{{ course.totalHighScore.toLocaleString() }}</div>
            </div>
            <div class="w50 pa-s ta-l">
              <p class="col-sub fz-s">{{ t('results_practice_clear_count') }}</p>
              <div class="ta-r fz-ll fw-b mb-ss">{{ course.clearCount }}</div>
            </div>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w50 pa-s ta-l">
              <p class="col-sub fz-s">{{ t('results_practice_all_s') }}</p>
              <div class="ta-r fz-ll fw-b mb-ss">{{ course.allSClearCount }}</div>
            </div>
          </div>
          <p v-if="course.scenes.length === 0" class="official-stat-note fz-xs">
            {{ t('results_practice_empty') }}
          </p>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('results_practice_scene_title') }}</p>
      </h3>
      <ul>
        <li v-for="seq in sceneSeqs" :key="seq" class="item pa-m">
          <p class="fw-b ta-l">{{ t('results_practice_scene', [seq]) }}</p>
          <div class="ds-fx fx-va-c">
            <div class="w50 pa-s ta-l">
              <p class="col-sub fz-s">{{ t('results_practice_scene_high') }}</p>
              <div class="ta-r fz-ll fw-b mb-ss">{{ scoreFor(seq).toLocaleString() }}</div>
            </div>
          </div>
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
