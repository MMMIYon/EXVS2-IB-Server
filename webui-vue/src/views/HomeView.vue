<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { newsApi } from '@/api/news'
import { portalApi } from '@/api/portal'
import { pickNewsTitle, type NewsArticleDto, type PortalMailItem } from '@/api/types'
import ChooseLanguage from '@/components/ChooseLanguage.vue'
import MenuGrid from '@/components/MenuGrid.vue'
import { useAuthStore } from '@/stores/auth'

const { t, locale } = useI18n()
const auth = useAuthStore()

const NEWS_TABS = [
  { key: 'all', resKey: 's_news_all' },
  { key: 'update', resKey: 's_news_update' },
  { key: 'event', resKey: 's_news_event' },
  { key: 'notice', resKey: 's_news_notice' },
  { key: 'other', resKey: 's_news_other' },
] as const

const activeTab = ref<string>('all')
const newsLoading = ref(true)
const news = ref<NewsArticleDto[]>([])
const unreadMail = ref(0)
const mailItems = ref<PortalMailItem[]>([])

async function loadNews() {
  newsLoading.value = true
  try {
    news.value = (await newsApi.list(1, 3, activeTab.value)) || []
  } catch {
    news.value = []
  } finally {
    newsLoading.value = false
  }
}

async function loadMails() {
  if (!auth.accessCode || !auth.chipId) {
    return
  }
  try {
    const res = await portalApi.listMails(auth.accessCode, auth.chipId, 1, 5)
    if (res?.data) {
      unreadMail.value = res.data.unread || 0
      mailItems.value = res.data.items || []
    }
  } catch {
    // 站内信加载失败不影响首页
  }
}

async function selectTab(tab: string) {
  if (activeTab.value === tab) return
  activeTab.value = tab
  await loadNews()
}

function categoryLabel(category: string): string {
  switch (category) {
    case 'update':
      return t('s_news_update')
    case 'event':
      return t('s_news_event')
    case 'notice':
      return t('s_news_notice')
    default:
      return t('s_news_other')
  }
}

function categoryClass(category: string): string {
  if (category === 'update' || category === 'event' || category === 'notice') {
    return category
  }
  return 'other'
}

function formatNewsDate(publishedAt: number): string {
  if (!publishedAt) return ''
  const d = new Date(publishedAt * 1000)
  const mm = String(d.getMonth() + 1).padStart(2, '0')
  const dd = String(d.getDate()).padStart(2, '0')
  return `${mm}/${dd}`
}

function handleLogout() {
  auth.logout()
  unreadMail.value = 0
  mailItems.value = []
}

onMounted(async () => {
  await auth.loadCurrentCard(true)
  await Promise.all([loadNews(), loadMails()])
})
</script>

<template>
  <!-- hero -->
  <div class="site-logo">
    <img src="/images/ui/logo.png" alt="GUNDAM VS. MOBILE" />
  </div>

  <!-- login state -->
  <div v-if="!auth.loaded" class="mx-auto w90 mb-l"></div>
  <div v-else-if="!auth.userName" class="mx-auto w90 mb-l">
    <RouterLink to="/SingularCardLogin" class="btn-base strong">{{ t('login') }}</RouterLink>
  </div>
  <div v-else class="mx-auto w90 mb-l">
    <div class="btn-base strong official-account-name">{{ auth.userName }}</div>
  </div>

  <!-- notice -->
  <div class="mx-auto mb-l w90">
    <RouterLink class="link-important" to="/Mail">
      <span class="link-important-new col-danger fw-b">NEW</span>
      <span class="link-important-text">
        {{ t('index_update') }}
        <span v-if="unreadMail > 0"> · 您有 {{ unreadMail }} 封未读站内信</span>
      </span>
      <img class="btn-base-important" src="/images/ui/link_important.png" alt="" />
    </RouterLink>
  </div>

  <!-- information -->
  <div class="box">
    <h3 class="official-info-head">
      <p>{{ t('s_information') }}</p>
      <div class="official-info-lang">
        <ChooseLanguage />
      </div>
    </h3>
    <ul class="pt-l">
      <li class="item pa-m">{{ t('index_warn') }}</li>
    </ul>
  </div>

  <!-- menu grid -->
  <div class="box">
    <h3>
      <p>{{ t('s_menu') }}</p>
    </h3>
    <MenuGrid variant="home" />
  </div>

  <!-- news -->
  <div class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('s_news') }}</p>
    </h3>
    <ul>
      <li class="item pa-m">
        <div class="segment-box fz-xs">
          <label
            v-for="tab in NEWS_TABS"
            :key="tab.key"
            class="tab_label"
            :class="{ active: activeTab === tab.key }"
            @click="selectTab(tab.key)"
          >
            <span class="label">{{ t(tab.resKey) }}</span>
          </label>
        </div>
      </li>

      <li v-if="newsLoading" class="item pa-m">Loading...</li>
      <template v-else>
        <template v-if="activeTab === 'other'">
          <li v-for="mail in mailItems" :key="`mail-${mail.id}`" class="item">
            <RouterLink class="right-arrow" to="/Mail">
              <p class="badge official-news-badge other fz-xs">站内信</p>
              <p class="datetime fz-xs">{{ mail.isRead ? '已读' : '未读' }}</p>
              <p>{{ mail.title }}</p>
            </RouterLink>
          </li>
        </template>

        <li v-if="news.length === 0 && !(activeTab === 'other' && mailItems.length > 0)" class="item pa-m">
          {{ t('s_news_empty') }}
        </li>

        <li v-for="item in news" :key="item.id" class="item">
          <RouterLink class="right-arrow" :to="`/news/${item.id}`">
            <p class="badge official-news-badge fz-xs" :class="categoryClass(item.category)">
              {{ categoryLabel(item.category) }}
            </p>
            <p class="datetime fz-xs">{{ formatNewsDate(item.publishedAt) }}</p>
            <p>{{ pickNewsTitle(item, locale) }}</p>
          </RouterLink>
        </li>
      </template>

      <li class="px-l py-s">
        <RouterLink to="/news" class="btn-base thin">{{ t('s_more') }}</RouterLink>
      </li>
    </ul>
  </div>

  <!-- support -->
  <div class="support ds-fx fx-wrap">
    <a href="https://github.com/Chiang-17/EXVS2-IB-Server" target="_blank" rel="noreferrer" class="fz-s">GitHub</a>
    <a href="#" class="official-logout" @click.prevent="handleLogout">{{ t('s_logout') }}</a>
  </div>
</template>
