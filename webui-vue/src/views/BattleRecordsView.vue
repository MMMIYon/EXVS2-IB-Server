<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { recordsApi, type BattleHistorySummary } from '@/api/records'
import BattleRecordCards from '@/components/BattleRecordCards.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const chipId = computed(() => String(route.params.chipId || ''))
const loading = ref(true)
const error = ref<string | null>(null)
const summaries = ref<BattleHistorySummary[]>([])

onMounted(async () => {
  const code = auth.accessCode.trim()
  if (!code) {
    await router.replace('/SingularCardLogin')
    return
  }

  try {
    summaries.value = (await recordsApi.getRecentBattleHistories(code, chipId.value)) || []
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div v-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="pa-m">{{ error }}</li></ul>
  </div>

  <div v-else-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="pa-m">...</li></ul>
  </div>

  <template v-else>
    <h2>
      <p class="header-title"><span class="category-icon result"></span>{{ t('s_battle_records') }}</p>
    </h2>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('battle_histories') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <p v-if="summaries.length === 0" class="official-stat-note">{{ t('results_no_history') }}</p>
          <BattleRecordCards v-else :summaries="summaries" />
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
