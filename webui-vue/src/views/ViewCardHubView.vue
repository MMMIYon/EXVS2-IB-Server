<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { recordsApi, type OfficialPlayerHeaderDto } from '@/api/records'
import OfficialPlayerHeader from '@/components/OfficialPlayerHeader.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const chipId = computed(() => String(route.params.chipId || ''))
const encodedChipId = computed(() => encodeURIComponent(chipId.value))
const loading = ref(true)
const error = ref<string | null>(null)
const playerHeader = ref<OfficialPlayerHeaderDto | null>(null)

async function load() {
  loading.value = true
  error.value = null
  const code = auth.accessCode.trim()
  if (!code) {
    await router.replace('/SingularCardLogin')
    return
  }

  try {
    playerHeader.value = await recordsApi.getOfficialHeader(code, chipId.value)
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch(chipId, load)
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="pa-m">{{ error }}</li></ul>
  </div>

  <template v-else>
    <OfficialPlayerHeader v-if="playerHeader && playerHeader.cardId > 0" :header="playerHeader" />

    <h2>
      <p class="header-title"><span class="category-icon result"></span>{{ t('s_results') }}</p>
    </h2>

    <!-- 総合戦績 -->
    <div class="box ta-c">
      <h3>
        <p class="col-stand fw-b">{{ t('battle_records_overall_title') }}</p>
      </h3>
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodedChipId}/overall`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('battle_records_tab_overall') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>

    <!-- 排位 -->
    <div class="box ta-c">
      <h3>
        <p class="col-stand fw-b">{{ t('results_section_classmatch') }}</p>
      </h3>
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodedChipId}/classmatch`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('battle_records_tab_overall') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodedChipId}/ms?mode=classmatch`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('battle_records_tab_mobile_suit') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink to="/Records/ClassMatch" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_classmatch_history') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>

    <!-- 其他 -->
    <div class="box ta-c">
      <h3>
        <p class="col-stand fw-b">{{ t('results_other_section') }}</p>
      </h3>
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodedChipId}/offline`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_offline_stats') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink :to="`/Cards/ViewDetail/${encodedChipId}/ms?mode=offline`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('battle_records_tab_mobile_suit') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink to="/Records?mode=offline" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_offline_history') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink to="/Records/Route" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_route_battle') }}</p>
          </RouterLink>
        </li>
        <li class="item">
          <RouterLink to="/Records/Practice" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('results_practice_course') }}</p>
          </RouterLink>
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
