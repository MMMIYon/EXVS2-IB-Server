<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import type { PortalGroupMemberView, PortalGroupView } from '@/api/types'
import OfficialTeamCard from '@/components/OfficialTeamCard.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const partnerCardId = computed(() => Number(route.params.partnerCardId || 0))
const loading = ref(true)
const error = ref<string | null>(null)
const group = ref<PortalGroupView | null>(null)
const target = ref<PortalGroupMemberView | null>(null)
const teamName = ref('')
const showTransferModal = ref(false)
const showKickModal = ref(false)

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const res = await socialApi.getMyGroup(auth.accessCode, auth.chipId)
    group.value = res?.data ?? null
    target.value = (group.value?.members ?? []).find((m) => m.cardId === partnerCardId.value && !m.isSelf) ?? null
    teamName.value = target.value?.teamName ?? ''
  } catch (e: unknown) {
    error.value = e instanceof Error ? e.message : String(e)
  }

  loading.value = false
})

function openTransferModal() {
  if (group.value?.isLeader) showTransferModal.value = true
}

function openKickModal() {
  if (group.value?.isLeader) showKickModal.value = true
}

async function saveTeamName() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.updateGroupMemberTeamName(
      auth.accessCode,
      auth.chipId,
      partnerCardId.value,
      teamName.value,
    )
    if (res?.success) {
      if (target.value) target.value.teamName = teamName.value.trim()
      toast.success(res.message || '保存成功')
    } else {
      toast.warning(res?.message || '保存失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}

async function transferLeader() {
  showTransferModal.value = false
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.transferGroupLeader(auth.accessCode, auth.chipId, partnerCardId.value)
    if (res?.success) {
      toast.success(res.message || '队长已转让')
      router.push('/Group/Members')
    } else {
      toast.warning(res?.message || '操作失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}

async function kickMember() {
  showKickModal.value = false
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.kickGroupMember(auth.accessCode, auth.chipId, partnerCardId.value)
    if (res?.success) {
      toast.success(res.message || '已移出团队')
      router.push('/Group/Members')
    } else {
      toast.warning(res?.message || '操作失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('s_friend_group') }}</p></h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="!group || !target" class="box">
    <ul><li class="item pa-m">{{ error || '未找到该团队成员。' }}</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <ul>
        <li class="item pa-m">
          <OfficialTeamCard
            :partner-ms-id="target.msId"
            :partner-name="target.name"
            :player-level="target.playerLevel"
            :badge-id="target.badgeId"
            :open-player-level="target.openPlayerLevel"
            :solo-class-id="target.soloClassId"
            :solo-grade="target.soloGrade"
            :team-class-id="target.teamClassId"
            :team-grade="target.teamGrade"
            :partner-win="target.winCount"
            :partner-lose="target.battleCount >= target.winCount ? target.battleCount - target.winCount : 0"
            :last-played-at="target.lastPlayedAt"
            :team-name="target.teamName"
            :team-win="target.teamWin"
            :team-lose="target.teamLose"
            :group-tag-point="target.groupTagPoint"
            :is-group="true"
            :is-leader="target.role === 1"
          />
        </li>
      </ul>
    </div>

    <div class="box">
      <h3><p class="col-stand fw-b">团队成员设置</p></h3>
      <ul>
        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">修改队伍名称</h4>
          <input
            v-model="teamName"
            type="text"
            class="input-txt mb-m"
            maxlength="12"
            placeholder="请输入队伍名称（最多12字）"
          />
          <button type="button" class="btn-base w100" @click="saveTeamName">保存队伍名称</button>
        </li>
        <li class="item" :class="{ disabled: !group.isLeader }">
          <a href="#" class="right-arrow" @click.prevent="openTransferModal">
            <p class="fz-l fw-b col-stand pa-s">转让队长</p>
          </a>
        </li>
        <li class="item" :class="{ disabled: !group.isLeader }">
          <a href="#" class="right-arrow" @click.prevent="openKickModal">
            <p class="fz-l fw-b col-stand pa-s">移出团队</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Group/Members" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>

  <div v-if="showTransferModal && target" class="snow-modal-backdrop" @click="showTransferModal = false">
    <div class="snow-modal-panel" @click.stop>
      <div class="box">
        <h3><p class="col-stand fw-b">转让队长</p></h3>
        <ul>
          <li class="item pa-m">
            <p class="fz-s ta-c">确定要将队长转让给「{{ target.name }}」吗？</p>
          </li>
          <li class="item pa-m ds-fx">
            <button type="button" class="btn-base denial mr-ss" @click="showTransferModal = false">取消</button>
            <button type="button" class="btn-base ml-ss" @click="transferLeader">确定转让</button>
          </li>
        </ul>
      </div>
    </div>
  </div>

  <div v-if="showKickModal && target" class="snow-modal-backdrop" @click="showKickModal = false">
    <div class="snow-modal-panel" @click.stop>
      <div class="box">
        <h3><p class="col-stand fw-b">移出团队</p></h3>
        <ul>
          <li class="item pa-m">
            <p class="fz-s ta-c">确定要将「{{ target.name }}」移出团队吗？</p>
          </li>
          <li class="item pa-m ds-fx">
            <button type="button" class="btn-base mr-ss" @click="showKickModal = false">取消</button>
            <button type="button" class="btn-base denial ml-ss" @click="kickMember">确定移出</button>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
