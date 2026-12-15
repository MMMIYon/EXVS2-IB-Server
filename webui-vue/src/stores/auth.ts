import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { cardApi } from '@/api/card'
import type { BareboneCardProfile } from '@/api/types'

// 复用 Blazor 版本的 localStorage key，保证登录态平滑衔接
const ACCESS_CODE_STORAGE_KEY = 'accessCode'

export const useAuthStore = defineStore('auth', () => {
  const accessCode = ref<string>(localStorage.getItem(ACCESS_CODE_STORAGE_KEY) || '')
  const profile = ref<BareboneCardProfile | null>(null)
  const loaded = ref(false)
  const loading = ref(false)

  const isAuthenticated = computed(() => Boolean(profile.value && profile.value.cardId > 0))
  const chipId = computed(() => profile.value?.chipId || '')
  const userName = computed(() => profile.value?.userName || '')

  function setAccessCode(code: string) {
    accessCode.value = code
    try {
      localStorage.setItem(ACCESS_CODE_STORAGE_KEY, code)
    } catch {
      // ignore storage errors
    }
  }

  async function loadCurrentCard(force = false): Promise<BareboneCardProfile | null> {
    if (loaded.value && !force) {
      return profile.value
    }

    loading.value = true
    try {
      const code = accessCode.value.trim()
      if (!code) {
        profile.value = null
        return null
      }
      const res = await cardApi.getByAccessCode(code)
      if (res && res.cardId > 0) {
        profile.value = res
        return res
      }
      profile.value = null
      return null
    } catch {
      profile.value = null
      return null
    } finally {
      loaded.value = true
      loading.value = false
    }
  }

  async function login(inputChipId: string, inputAccessCode: string): Promise<boolean> {
    const chip = inputChipId.trim()
    const code = inputAccessCode.trim()
    if (!chip || !code) {
      return false
    }

    const res = await cardApi.authorize({
      cardId: 0,
      chipId: chip,
      accessCode: code,
    })

    if (!res?.success) {
      return false
    }

    setAccessCode(code)
    await loadCurrentCard(true)
    return true
  }

  function logout() {
    setAccessCode('')
    profile.value = null
    loaded.value = true
  }

  return {
    accessCode,
    profile,
    loaded,
    loading,
    isAuthenticated,
    chipId,
    userName,
    setAccessCode,
    loadCurrentCard,
    login,
    logout,
  }
})
