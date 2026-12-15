<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import type { PortalGroupView } from '@/api/types'
import GroupTagBanner from '@/components/GroupTagBanner.vue'
import OfficialTeamCard from '@/components/OfficialTeamCard.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'
import { formatRate } from '@/utils/gameFormat'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const groupId = computed(() => Number(route.params.groupId || 0))
const backHref = computed(() => {
  const from = typeof route.query.from === 'string' ? route.query.from.trim() : ''
  if (!from) return '/Group/Join'
  return from.startsWith('/') ? from : `/${from}`
})

const loading = ref(true)
const message = ref<string | null>(null)
const group = ref<PortalGroupView | null>(null)
const alreadyInGroup = ref(false)

const totalBattles = computed(() =>
  group.value ? (group.value.totalGroupWin ?? 0) + (group.value.totalGroupLose ?? 0) : 0,
)

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const detail = await socialApi.getGroupDetail(groupId.value, auth.accessCode, auth.chipId)
    group.value = detail?.data ?? null
    if (!group.value) {
      message.value = detail?.message ?? null
    }
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }

  try {
    const mine = await socialApi.getMyGroup(auth.accessCode, auth.chipId)
    alreadyInGroup.value = !!mine?.data
  } catch {
    alreadyInGroup.value = false
  }

  loading.value = false
})

async function joinGroup() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.joinGroup(auth.accessCode, auth.chipId, { groupId: groupId.value })
    if (res?.success) {
      toast.success(res.message || '已加入团队')
      router.push('/Social/team')
    } else {
      toast.warning(res?.message || '加入失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>团队详情</p></h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="!group" class="box">
    <ul><li class="item pa-m">{{ message || '团队不存在。' }}</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ group.name }}</p></h3>
      <ul>
        <li class="item pa-m">
          <GroupTagBanner
            :name="group.name"
            :total-group-tag-point="group.totalGroupTagPoint"
            :emblem-base-id="group.emblemBaseId"
            :emblem-parts-id="group.emblemPartsId"
            :emblem-effect-id="group.emblemEffectId"
          />
        </li>
        <li v-if="group.description && group.description.trim()" class="item pa-m">
          <p class="col-sub fz-xs mb-ss">团队简介</p>
          <p class="fz-s">{{ group.description }}</p>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">{{ t('profile_member_total_record') }}</p>
            <div class="w65 fz-s fw-b ta-r">
              {{ totalBattles.toLocaleString() }}<span class="col-sub fz-xs fw-n">{{ t('profile_battle_unit') }}</span>
              {{ (group.totalGroupWin ?? 0).toLocaleString() }}<span class="col-sub fz-xs fw-n">{{ t('profile_win_unit') }}</span>
              {{ formatRate(group.totalGroupWin ?? 0, totalBattles, 1) }}<span class="col-sub fz-xs fw-n">%</span>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">团队排名</p>
            <div class="w65 fz-s fw-b ta-r">
              {{ group.groupRank }}<span class="col-sub fz-xs fw-n">th</span>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">公开招募</p>
            <div class="w65 fz-s fw-b ta-r">
              <span class="status-badge fz-xs" :class="{ unset: !group.recruiting }">
                {{ group.recruiting ? '公开招募中' : '仅邀请码加入' }}
              </span>
            </div>
          </div>
        </li>
        <li v-if="group.recruiting && !alreadyInGroup" class="item pa-m">
          <button type="button" class="btn-base w100" @click="joinGroup">{{ t('group_join_button') }}</button>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3><p class="col-stand fw-b">团队成员（{{ group.memberCount }}）</p></h3>
      <ul>
        <li v-for="member in group.members ?? []" :key="member.cardId" class="item pa-m">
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
            :is-group="true"
            :is-leader="member.role === 1"
            :hide-team-section="true"
          />
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink :to="backHref" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
