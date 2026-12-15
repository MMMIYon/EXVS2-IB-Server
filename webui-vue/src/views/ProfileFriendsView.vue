<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { portalApi } from '@/api/portal'
import type { PortalTagTeamView } from '@/api/types'
import OfficialTeamCard from '@/components/OfficialTeamCard.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const route = useRoute()
const auth = useAuthStore()
const toast = useToastStore()

const chipId = computed(() => String(route.params.chipId || ''))
const loading = ref(true)
const teams = ref<PortalTagTeamView[]>([])

onMounted(async () => {
  try {
    const code = auth.accessCode.trim()
    const chip = chipId.value.trim()
    if (!code || !chip) return

    const res = await portalApi.listTagTeams(code, chip)
    teams.value = res?.data ?? []
  } catch (e) {
    toast.error(e instanceof Error ? e.message : String(e))
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon friend"></span>{{ t('friend_tab') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('friend_list_title') }}</p>
    </h3>
    <ul>
      <li v-if="teams.length === 0" class="item pa-m">
        <p class="fz-s">当前没有好友</p>
      </li>
      <li v-for="(team, idx) in teams" v-else :key="`${team.partnerName}-${idx}`" class="item pa-m">
        <OfficialTeamCard
          :partner-ms-id="team.partnerMsId"
          :partner-name="team.partnerName"
          :player-level="team.partnerPlayerLevel"
          :badge-id="team.partnerBadgeId"
          :open-player-level="team.partnerOpenPlayerLevel"
          :solo-class-id="team.partnerSoloClassId"
          :solo-grade="team.partnerSoloGrade"
          :team-class-id="team.partnerTeamClassId"
          :team-grade="team.partnerTeamGrade"
          :partner-win="team.partnerWin"
          :partner-lose="team.partnerLose"
          :last-played-at="team.lastPlayedAt"
          :team-name="team.teamName"
          :team-win="team.teamWin"
          :team-lose="team.teamLose"
          :online-tag="team.onlineTag"
          :group-tag-point="team.groupTagPoint"
          :is-group="false"
        />
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink :to="`/Cards/Profile/${encodeURIComponent(chipId)}`" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
