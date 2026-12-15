<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { socialApi } from '@/api/social'
import type { PortalGroupView } from '@/api/types'
import OfficialTeamCard from '@/components/OfficialTeamCard.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()

const loading = ref(true)
const group = ref<PortalGroupView | null>(null)
const message = ref<string | null>(null)

const selfMember = computed(() => (group.value?.members ?? []).find((m) => m.isSelf) ?? null)
const otherMembers = computed(() => (group.value?.members ?? []).filter((m) => !m.isSelf))

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const res = await socialApi.getMyGroup(auth.accessCode, auth.chipId)
    group.value = res?.data ?? null
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }

  loading.value = false
})
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('s_friend_group') }}</p></h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="!group" class="box">
    <ul><li class="item pa-m">{{ message || t('team_not_joined') }}</li></ul>
  </div>

  <template v-else>
    <div v-if="selfMember" class="box">
      <h3><p class="col-stand fw-b">{{ group.name }}</p></h3>
      <ul>
        <li class="item pa-m">
          <OfficialTeamCard
            :partner-ms-id="selfMember.msId"
            :partner-name="selfMember.name"
            :player-level="selfMember.playerLevel"
            :badge-id="selfMember.badgeId"
            :open-player-level="true"
            :solo-class-id="selfMember.soloClassId"
            :solo-grade="selfMember.soloGrade"
            :team-class-id="selfMember.teamClassId"
            :team-grade="selfMember.teamGrade"
            :partner-win="selfMember.winCount"
            :partner-lose="selfMember.battleCount >= selfMember.winCount ? selfMember.battleCount - selfMember.winCount : 0"
            :last-played-at="selfMember.lastPlayedAt"
            :is-group="true"
            :is-leader="selfMember.role === 1"
            :hide-team-section="true"
          />
        </li>
      </ul>
    </div>

    <div class="box">
      <h3><p class="col-stand fw-b">队员列表</p></h3>
      <ul>
        <li v-if="otherMembers.length === 0" class="item pa-m">
          <p class="fz-s">团队中暂无其他成员</p>
        </li>
        <li v-for="member in otherMembers" :key="member.cardId" class="item">
          <RouterLink :to="`/Group/Member/Setting/${member.cardId}`" class="right-arrow">
            <OfficialTeamCard
              :partner-ms-id="member.msId"
              :partner-name="member.name"
              :player-level="member.playerLevel"
              :badge-id="member.badgeId"
              :open-player-level="member.openPlayerLevel"
              :solo-class-id="member.soloClassId"
              :solo-grade="member.soloGrade"
              :team-class-id="member.teamClassId"
              :team-grade="member.teamGrade"
              :partner-win="member.winCount"
              :partner-lose="member.battleCount >= member.winCount ? member.battleCount - member.winCount : 0"
              :last-played-at="member.lastPlayedAt"
              :team-name="member.teamName"
              :team-win="member.teamWin"
              :team-lose="member.teamLose"
              :group-tag-point="member.groupTagPoint"
              :is-group="true"
              :is-leader="member.role === 1"
            />
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Social/team" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
