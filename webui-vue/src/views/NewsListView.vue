<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { newsApi } from '@/api/news'
import { pickNewsTitle, type NewsArticleDto } from '@/api/types'
import { formatTimestamp } from '@/utils/gameFormat'

const { t, locale } = useI18n()

const PAGE_SIZE = 8
const TABS = [
  { key: 'all', resKey: 's_news_all' },
  { key: 'update', resKey: 's_news_update' },
  { key: 'event', resKey: 's_news_event' },
  { key: 'notice', resKey: 's_news_notice' },
  { key: 'other', resKey: 's_news_other' },
] as const

const activeTab = ref('all')
const page = ref(1)
const pageCount = ref(1)
const loading = ref(true)
const items = ref<NewsArticleDto[]>([])

async function load() {
  loading.value = true
  try {
    const [current, next] = await Promise.all([
      newsApi.list(page.value, PAGE_SIZE, activeTab.value),
      newsApi.list(page.value + 1, PAGE_SIZE, activeTab.value).catch(() => []),
    ])
    items.value = current || []
    pageCount.value = Math.max(page.value, next && next.length > 0 ? page.value + 1 : page.value)
  } catch {
    items.value = []
  } finally {
    loading.value = false
  }
}

async function selectTab(tab: string) {
  if (activeTab.value === tab) return
  activeTab.value = tab
  page.value = 1
  await load()
}

async function prevPage() {
  if (page.value <= 1) return
  page.value -= 1
  await load()
}

async function nextPage() {
  if (page.value >= pageCount.value) return
  page.value += 1
  await load()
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
  if (category === 'update' || category === 'event' || category === 'notice') return category
  return 'other'
}

onMounted(load)
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 result"></span>{{ t('s_news') }}</p>
  </h2>

  <div class="box">
    <ul>
      <li class="item pa-m">
        <div class="segment-box fz-xs">
          <label
            v-for="tab in TABS"
            :key="tab.key"
            class="tab_label"
            :class="{ active: activeTab === tab.key }"
            @click="selectTab(tab.key)"
          >
            <span class="label">{{ t(tab.resKey) }}</span>
          </label>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li v-if="loading" class="item pa-m">Loading...</li>
      <li v-else-if="items.length === 0" class="item pa-m">{{ t('s_news_empty') }}</li>
      <li v-for="item in items" v-else :key="item.id" class="item">
        <RouterLink class="right-arrow" :to="`/news/${item.id}`">
          <p class="badge official-news-badge fz-xs" :class="categoryClass(item.category)">
            {{ categoryLabel(item.category) }}
          </p>
          <p class="datetime fz-xs">{{ item.publishedAt ? formatTimestamp(item.publishedAt, 'md') : '' }}</p>
          <p>{{ pickNewsTitle(item, locale) }}</p>
        </RouterLink>
      </li>
    </ul>

    <div v-if="pageCount > 1" class="official-pager">
      <button type="button" class="btn-base thin" :disabled="page <= 1" @click="prevPage">‹</button>
      <span class="official-pager-info">{{ page }} / {{ pageCount }}</span>
      <button type="button" class="btn-base thin" :disabled="page >= pageCount" @click="nextPage">›</button>
    </div>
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
