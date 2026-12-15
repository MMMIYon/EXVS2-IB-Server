<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import type { PortalTagTeamView } from '@/api/types'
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
const team = ref<PortalTagTeamView | null>(null)
const teamName = ref('')
const onlineTag = ref(false)
const showDeleteModal = ref(false)

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const res = await socialApi.getTagTeamDetail(partnerCardId.value, auth.accessCode, auth.chipId)
    team.value = res?.data ?? null
    if (team.value) {
      teamName.value = team.value.teamName ?? ''
      onlineTag.value = !!team.value.onlineTag
    } else {
      error.value = res?.message ?? null
    }
  } catch (e: unknown) {
    error.value = e instanceof Error ? e.message : String(e)
  }

  loading.value = false
})

async function save() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.updateTagTeam(
      auth.accessCode,
      auth.chipId,
      partnerCardId.value,
      teamName.value,
      onlineTag.value,
    )
    if (res?.success) {
      if (team.value) {
        team.value.teamName = teamName.value.trim()
        team.value.onlineTag = onlineTag.value
      }
      toast.success(res.message || '保存成功')
    } else {
      toast.warning(res?.message || '保存失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}

async function remove() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.deleteTagTeam(auth.accessCode, auth.chipId, partnerCardId.value)
    if (res?.success) {
      toast.success(res.message || '已删除')
      router.push('/Social/friend')
    } else {
      toast.warning(res?.message || '删除失败')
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

  <template v-else-if="!team">
    <div class="box">
      <ul><li class="item pa-m">{{ error || '未找到该好友搭档。' }}</li></ul>
    </div>
    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/Social/friend" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>

  <template v-else>
    <div class="box">
      <ul>
        <li class="item pa-m">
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
      <h3><p class="col-stand fw-b">队伍资料</p></h3>
      <ul>
        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">队伍名称</h4>
          <input
            v-model="teamName"
            type="text"
            class="input-txt"
            maxlength="12"
            placeholder="请输入队伍名称"
          />
          <p class="pt-l pb-l fz-s mt-s">请输入不超过 12 个字符的队伍名称。</p>
        </li>
        <li class="item pa-m">
          <label class="snow-switch">
            <input v-model="onlineTag" type="checkbox" />
            <span class="snow-switch-slider"></span>
            <span class="fz-s">店外队伍（Online Tag）</span>
          </label>
        </li>
        <li class="item pa-m">
          <div class="ds-fx">
            <button type="button" class="btn-base mr-ss" @click="save">保存</button>
            <button type="button" class="btn-base denial ml-ss" @click="showDeleteModal = true">删除</button>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/Social/friend" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>

  <div v-if="showDeleteModal" class="snow-modal-backdrop" @click="showDeleteModal = false">
    <div class="snow-modal-panel" @click.stop>
      <div class="box">
        <h3><p class="col-stand fw-b">移除成员</p></h3>
        <ul>
          <li class="item pa-m">
            <div class="w90 prompt-area mx-auto fz-m fw-b">
              <p class="ta-c">请注意，删除后队伍数据将被清除！</p>
            </div>
          </li>
          <li class="item pa-m">
            <div class="ds-fx">
              <button type="button" class="btn-base mr-ss" @click="showDeleteModal = false">取消</button>
              <button type="button" class="btn-base denial ml-ss" @click="remove">确定删除</button>
            </div>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
