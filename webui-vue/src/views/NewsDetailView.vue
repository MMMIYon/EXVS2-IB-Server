<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { newsApi } from '@/api/news'
import { pickNewsBody, pickNewsTitle, type NewsArticleDto } from '@/api/types'
import { formatTimestamp } from '@/utils/gameFormat'

const { t, locale } = useI18n()
const route = useRoute()

const loading = ref(true)
const article = ref<NewsArticleDto | null>(null)

async function load() {
  loading.value = true
  try {
    const id = Number(route.params.id)
    article.value = Number.isFinite(id) ? await newsApi.detail(id) : null
  } catch {
    article.value = null
  } finally {
    loading.value = false
  }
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
watch(() => route.params.id, load)
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
  </div>

  <div v-else-if="!article" class="box">
    <h3><p>{{ t('s_news_empty') }}</p></h3>
  </div>

  <template v-else>
    <h2>
      <p class="header-title"><span class="category-icon2 result"></span>{{ t('s_news') }}</p>
    </h2>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ pickNewsTitle(article, locale) }}</p>
      </h3>
      <ul class="pt-l">
        <li class="item pa-m ds-fx fx-va-c fx-hz-sb">
          <span class="badge official-news-badge fz-xs" :class="categoryClass(article.category)">
            {{ categoryLabel(article.category) }}
          </span>
          <span class="datetime fz-xs">
            {{ article.publishedAt ? formatTimestamp(article.publishedAt, 'ymdHm') : '' }}
          </span>
        </li>
        <li class="item pa-m official-news-body">{{ pickNewsBody(article, locale) }}</li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/news" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
