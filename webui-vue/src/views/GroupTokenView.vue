<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { socialApi } from '@/api/social'
import type { PortalTokenView } from '@/api/types'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()

const message = ref<string | null>(null)
const token = ref<PortalTokenView | null>(null)

function formatLocalDateTime(iso: string): string {
  const dt = new Date(iso)
  if (Number.isNaN(dt.getTime())) return iso
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${dt.getFullYear()}-${pad(dt.getMonth() + 1)}-${pad(dt.getDate())} ${pad(dt.getHours())}:${pad(dt.getMinutes())}`
}

onMounted(async () => {
  await auth.loadCurrentCard()
})

async function generate() {
  if (!auth.accessCode || !auth.chipId) return
  message.value = null

  try {
    const res = await socialApi.createToken(auth.accessCode, auth.chipId, 'group')
    if (res?.success && res.data) {
      token.value = res.data
    } else {
      message.value = res?.message ?? null
    }
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('group_token_title') }}</p></h2>

  <div v-if="message" class="box">
    <ul><li class="item pa-m">{{ message }}</li></ul>
  </div>

  <div class="box">
    <ul>
      <li class="item pa-m">
        <p class="fz-s mb-m">{{ t('group_token_hint') }}</p>
        <button type="button" class="btn-base w100" @click="generate">{{ t('group_token_generate') }}</button>
      </li>
      <li v-if="token" class="item pa-m">
        <p class="fz-s">{{ t('group_token_value') }}</p>
        <p class="prompt-area fz-m fw-b" style="word-break: break-all">{{ token.token }}</p>
        <p class="fz-xs col-sub">{{ t('group_token_expires') }} {{ formatLocalDateTime(token.expiresAt) }}</p>
      </li>
    </ul>
  </div>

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
