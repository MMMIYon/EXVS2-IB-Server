<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const confirmed = ref(false)

onMounted(async () => {
  await auth.loadCurrentCard()
})

async function quitGroup() {
  if (!confirmed.value || !auth.accessCode || !auth.chipId) return

  try {
    const res = await socialApi.quitGroup(auth.accessCode, auth.chipId)
    if (res?.success) {
      toast.success(res.message || '已退出团队')
      router.push('/Social/team')
    } else {
      toast.warning(res?.message || '退出失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('s_friend_group') }}</p></h2>

  <div class="box">
    <h3><p class="col-stand fw-b">退出团队</p></h3>
    <ul>
      <li class="item pa-m">
        <p class="fz-s">请注意，退出团队后所有 <span class="col-danger">无数据的</span> 团队队伍将解散，</p>
        <p class="fz-s mb-l">存在数据的固定搭档将继续保留为好友队伍；</p>
        <p class="fz-s mb-l">若你是队长且仍有其他成员，队长权限将自动顺延给最早加入的成员；若团队中无其他成员，团队将自动解散！</p>

        <div class="mb-l">
          <label class="snow-switch">
            <input v-model="confirmed" type="checkbox" />
            <span class="snow-switch-slider"></span>
            <span class="fz-s">我已明白，并确认退出团队</span>
          </label>
        </div>

        <div class="ds-fx">
          <button
            type="button"
            class="btn-base denial mr-ss"
            :class="{ disabled: !confirmed }"
            :disabled="!confirmed"
            @click="quitGroup"
          >
            确认退出
          </button>
          <RouterLink to="/Social/team" class="btn-base ml-ss">取消</RouterLink>
        </div>
      </li>
    </ul>
  </div>
</template>
