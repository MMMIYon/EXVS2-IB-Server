<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { portalApi } from '@/api/portal'
import { socialApi } from '@/api/social'
import type { PortalGroupView, PortalTagTeamView } from '@/api/types'
import GroupTagBanner from '@/components/GroupTagBanner.vue'
import OfficialTeamCard from '@/components/OfficialTeamCard.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'
import { formatRate, groupPointLevel } from '@/utils/gameFormat'

const { t } = useI18n()
const route = useRoute()
const auth = useAuthStore()
const toast = useToastStore()

const tab = ref<'friend' | 'team'>('friend')
const loading = ref(true)
const unread = ref(0)
const teams = ref<PortalTagTeamView[]>([])
const myGroup = ref<PortalGroupView | null>(null)

function syncTabFromRoute() {
  const initial = String(route.params.initialTab ?? '').toLowerCase()
  if (initial === 'team' || initial === 'group') {
    tab.value = 'team'
  } else if (initial === 'friend') {
    tab.value = 'friend'
  }
}

watch(
  () => route.params.initialTab,
  () => {
    syncTabFromRoute()
  },
  { immediate: true },
)

const totalGroupBattles = computed(() =>
  myGroup.value ? (myGroup.value.totalGroupWin ?? 0) + (myGroup.value.totalGroupLose ?? 0) : 0,
)

async function loadData() {
  loading.value = true
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const teamRes = await socialApi.listTagTeams(auth.accessCode, auth.chipId)
    teams.value = teamRes?.data ?? []
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }

  try {
    const groupRes = await socialApi.getMyGroup(auth.accessCode, auth.chipId)
    myGroup.value = groupRes?.data ?? null
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }

  try {
    const mailRes = await portalApi.listMails(auth.accessCode, auth.chipId, 1, 1)
    unread.value = mailRes?.data?.unread ?? 0
  } catch {
    unread.value = 0
  }

  loading.value = false
}

onMounted(loadData)
</script>

<template>
  <h2>
    <p class="header-title">
      <span class="category-icon friend"></span>
      {{ tab === 'friend' ? t('friend_tab') : t('team_tab') }}
    </p>
  </h2>

  <div class="w90 mx-auto my-l">
    <div class="segment-box">
      <label class="tab_label" :class="{ active: tab === 'friend' }" @click="tab = 'friend'">
        <span class="label">{{ t('friend_tab') }}</span>
      </label>
      <label class="tab_label" :class="{ active: tab === 'team' }" @click="tab = 'team'">
        <span class="label">{{ t('team_tab') }}</span>
      </label>
    </div>
  </div>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <template v-else-if="tab === 'friend'">
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('friend_list_title') }}</p></h3>
      <ul>
        <li v-if="teams.length === 0" class="item pa-m">
          <p class="fz-s">当前没有好友</p>
          <p class="fz-s mb-m">可点击“添加好友”通过好友码绑定固定搭档</p>
        </li>
        <template v-else>
          <li v-for="team in teams" :key="team.partnerCardId" class="item">
            <RouterLink :to="`/Friend/Profile/${team.partnerCardId}`" class="right-arrow">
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
            </RouterLink>
          </li>
        </template>
        <li class="item pa-m">
          <RouterLink to="/Friend/Recruit" class="btn-base thin">添加好友</RouterLink>
        </li>
      </ul>
    </div>
  </template>

  <template v-else>
    <div v-if="myGroup" class="box">
      <h3><p class="col-stand fw-b">{{ t('team_tab') }}</p></h3>
      <ul>
        <li class="item">
          <RouterLink v-if="myGroup.isLeader" to="/Group/Customize" class="right-arrow">
            <GroupTagBanner
              :name="myGroup.name"
              :total-group-tag-point="myGroup.totalGroupTagPoint"
              :emblem-base-id="myGroup.emblemBaseId"
              :emblem-parts-id="myGroup.emblemPartsId"
              :emblem-effect-id="myGroup.emblemEffectId"
            />
          </RouterLink>
          <div v-else class="pa-m">
            <GroupTagBanner
              :name="myGroup.name"
              :total-group-tag-point="myGroup.totalGroupTagPoint"
              :emblem-base-id="myGroup.emblemBaseId"
              :emblem-parts-id="myGroup.emblemPartsId"
              :emblem-effect-id="myGroup.emblemEffectId"
            />
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">{{ t('profile_member_total_record') }}</p>
            <div class="w65 fz-s fw-b ta-r">
              {{ totalGroupBattles.toLocaleString() }}<span class="col-sub fz-xs fw-n">{{ t('profile_battle_unit') }}</span>
              {{ (myGroup.totalGroupWin ?? 0).toLocaleString() }}<span class="col-sub fz-xs fw-n">{{ t('profile_win_unit') }}</span>
              {{ formatRate(myGroup.totalGroupWin ?? 0, totalGroupBattles, 1) }}<span class="col-sub fz-xs fw-n">%</span>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">团队排名</p>
            <div class="w65 fz-s fw-b ta-r">
              {{ myGroup.groupRank }}<span class="col-sub fz-xs fw-n">th</span>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <p class="col-sub fz-m">公开招募</p>
            <div class="w65 fz-s fw-b ta-r">
              <span class="status-badge fz-xs" :class="{ unset: !myGroup.recruiting }">
                {{ myGroup.recruiting ? '公开招募中' : '仅邀请码加入' }}
              </span>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <p class="col-sub fz-m">最高分队伍</p>
          <div class="mx-auto w90">
            <p class="tag-name ma-s pa-ss ta-c">
              {{ myGroup.maxTeamName && myGroup.maxTeamName.trim() ? myGroup.maxTeamName : '—' }}
            </p>
          </div>
          <div class="ds-fx fx-hz-s w90 mx-auto">
            <div class="w70"></div>
            <div class="w30 ta-r">
              <img
                :src="`/images/group/team_point/${groupPointLevel(myGroup.maxTeamPoint ?? 0)}.webp`"
                class="lazy class-img"
                alt=""
              />
            </div>
          </div>
        </li>
        <li class="item">
          <RouterLink to="/Group/Members" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('group_team_members') }}</p>
          </RouterLink>
        </li>
        <li v-if="myGroup.isLeader" class="item">
          <RouterLink to="/Group/Token" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('group_team_token') }}</p>
          </RouterLink>
        </li>
        <li class="item pa-m">
          <RouterLink to="/Group/Quit" class="btn-base denial w90 mx-auto">退出团队</RouterLink>
        </li>
      </ul>
    </div>

    <div v-else class="box">
      <h3><p class="col-stand fw-b">团队信息</p></h3>
      <ul>
        <li class="item pa-m">
          <p class="fz-s">{{ t('team_not_joined') }}</p>
          <p class="fz-s mb-m">{{ t('group_no_team_hint') }}</p>
        </li>
        <li class="item pa-m">
          <div class="ds-fx">
            <div class="w50 pr-s">
              <RouterLink to="/Group/Create" class="btn-base thin w100">{{ t('group_create_team') }}</RouterLink>
            </div>
            <div class="w50 pl-s">
              <RouterLink to="/Group/Join" class="btn-base thin w100">{{ t('group_join_team') }}</RouterLink>
            </div>
          </div>
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Mail" class="right-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_mail') }}{{ unread > 0 ? `（${unread}）` : '' }}</p>
        </RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
