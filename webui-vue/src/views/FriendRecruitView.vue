<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const partnerToken = ref('')
const generatedToken = ref('')
const showTokenModal = ref(false)

const canAdd = computed(() => partnerToken.value.trim().length === 25)

onMounted(async () => {
  await auth.loadCurrentCard()
})

async function generateToken() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.createToken(auth.accessCode, auth.chipId, 'partner')
    if (res?.success && res.data?.token) {
      generatedToken.value = res.data.token
      showTokenModal.value = true
    } else {
      toast.warning(res?.message || '生成失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}

async function copyToken() {
  try {
    await navigator.clipboard.writeText(generatedToken.value)
    toast.success('已复制到剪贴板')
  } catch {
    toast.info('请手动复制上方好友码')
  }
}

async function addByToken() {
  if (!canAdd.value || !auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.addTagTeamByToken(auth.accessCode, auth.chipId, partnerToken.value.trim())
    if (res?.success) {
      toast.success(res.message || '添加成功')
      router.push('/Social/friend')
    } else {
      toast.warning(res?.message || '添加失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('s_friend_group') }}</p></h2>

  <div class="box">
    <h3><p class="col-stand fw-b">用户信息</p></h3>
    <ul>
      <li class="item pa-m">
        <p class="fz-s">生成好友码后可将好友码发送给对方</p>
        <p class="fz-s mb-l">好友码仅可使用 <span class="col-danger">1次</span>，使用后立即失效（24小时有效）</p>
        <button type="button" class="btn-base w100" @click="generateToken">生成好友码</button>
      </li>
    </ul>
  </div>

  <div class="box">
    <h3><p class="col-stand fw-b">输入对方好友码</p></h3>
    <ul>
      <li class="item pa-m">
        <p class="fz-s mb-l">输入对方的 25 位好友码，然后点击添加即可建立固定搭档。</p>
        <div class="mb-l">
          <input
            v-model="partnerToken"
            type="text"
            class="w100 input-txt"
            maxlength="25"
            placeholder="输入对方的好友码"
          />
        </div>
        <button
          type="button"
          class="btn-base w100"
          :class="{ disabled: !canAdd }"
          :disabled="!canAdd"
          @click="addByToken"
        >
          添加
        </button>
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

  <div v-if="showTokenModal" class="snow-modal-backdrop" @click="showTokenModal = false">
    <div class="snow-modal-panel" @click.stop>
      <div class="box">
        <h3><p class="col-stand fw-b">您的好友码</p></h3>
        <ul>
          <li class="item pa-m">
            <div class="w90 prompt-area mx-auto fz-m fw-b">
              <p class="ta-c" style="word-break: break-all">{{ generatedToken }}</p>
            </div>
            <p class="pt-m fz-s ta-c">
              <span class="sub-caption fz-xs">好友码仅可使用一次</span>
            </p>
          </li>
          <li class="item pa-m ds-fx">
            <button type="button" class="btn-base mr-s" @click="copyToken">复制</button>
            <button type="button" class="btn-base denial ml-s" @click="showTokenModal = false">关闭</button>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>
