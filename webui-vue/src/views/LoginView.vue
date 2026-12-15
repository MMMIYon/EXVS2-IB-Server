<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()
const toast = useToastStore()

const chipId = ref('')
const accessCode = ref('')
const submitting = ref(false)

onMounted(() => {
  chipId.value = ''
  accessCode.value = ''
  auth.logout()
})

async function handleLogin() {
  if (submitting.value) return
  if (!chipId.value.trim() || !accessCode.value.trim()) {
    toast.error(t('invalid_user_login'))
    return
  }

  submitting.value = true
  try {
    const ok = await auth.login(chipId.value, accessCode.value)
    if (!ok) {
      toast.error(t('invalid_user_login'))
      return
    }
    await router.push('/')
  } catch {
    toast.error(t('invalid_user_login'))
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <h2>
    <p class="header-title">
      <span class="category-icon2 profile"></span>{{ t('login') }}
    </p>
  </h2>

  <div class="box">
    <h3>
      <p>{{ t('login') }}</p>
    </h3>
    <form @submit.prevent="handleLogin">
      <ul>
        <li class="pa-m">
          <span class="official-label">Chip ID</span>
          <input v-model="chipId" class="official-input" placeholder="Chip ID" autocomplete="username" />
        </li>
        <li class="pa-m">
          <span class="official-label">Access Code</span>
          <input
            v-model="accessCode"
            class="official-input"
            placeholder="Access Code"
            autocomplete="current-password"
          />
        </li>
        <li class="pa-m">
          <button type="submit" class="btn-base" :disabled="submitting">
            {{ t('login') }}
          </button>
        </li>
      </ul>
    </form>
  </div>

  <div class="box">
    <h3>
      <p>{{ t('login_hint') }}</p>
    </h3>
    <ul>
      <li class="pa-m">{{ t('access_code_can_be_found_from') }}：</li>
      <li class="pa-m">{{ t('access_code_source_1') }}</li>
      <li class="pa-m">
        <img src="/images/ui/login/BanaPassAccessCode.webp" style="max-width: 100%" alt="Access Code" />
      </li>
      <li class="pa-m">{{ t('access_code_or') }}</li>
      <li class="pa-m">{{ t('access_code_source_2') }}</li>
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
