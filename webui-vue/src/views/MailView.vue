<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { portalApi } from '@/api/portal'
import type { PortalMailItem } from '@/api/types'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()

const loading = ref(true)
const error = ref<string | null>(null)
const items = ref<PortalMailItem[]>([])
const total = ref(0)
const unread = ref(0)
const openId = ref<number | null>(null)

function kindLabel(kind: string): string {
  switch (kind) {
    case 'group':
      return '战队'
    case 'partner':
      return '搭档'
    default:
      return '系统'
  }
}

async function loadMails() {
  const res = await portalApi.listMails(auth.accessCode, auth.chipId, 1, 50)
  if (res?.data) {
    items.value = res.data.items || []
    total.value = res.data.total || 0
    unread.value = res.data.unread || 0
  }
}

async function toggleMail(mail: PortalMailItem) {
  openId.value = openId.value === mail.id ? null : mail.id
  if (openId.value === null || mail.isRead) return

  try {
    await portalApi.markMailRead(auth.accessCode, auth.chipId, mail.id)
    await loadMails()
  } catch {
    // 已读失败不影响阅读
  }
}

onMounted(async () => {
  if (!auth.accessCode) {
    error.value = '请先登录卡片。'
    loading.value = false
    return
  }

  try {
    const card = await auth.loadCurrentCard(true)
    if (!card || !card.chipId) {
      error.value = '找不到卡片。'
      loading.value = false
      return
    }
    await loadMails()
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon mail"></span>站内信</p>
  </h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">收件箱（未读 {{ unread }} / 共 {{ total }}）</p>
      </h3>
      <ul>
        <li v-if="items.length === 0" class="item pa-m">没有站内信。</li>
        <li v-for="mail in items" :key="mail.id" class="item">
          <a href="#" class="right-arrow" @click.prevent="toggleMail(mail)">
            <p class="datetime fz-xs">
              {{ kindLabel(mail.kind) }}
              <span v-if="!mail.isRead" class="battle-flag">未读</span>
            </p>
            <p class="fw-b">{{ mail.title }}</p>
            <p v-if="openId === mail.id" class="fz-s">{{ mail.body }}</p>
          </a>
        </li>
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
</template>
