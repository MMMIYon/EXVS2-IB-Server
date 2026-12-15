<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'

const { t } = useI18n()
const route = useRoute()

const chipId = computed(() => encodeURIComponent(String(route.params.chipId || '')))

const MENU_ITEMS = [
  { section: 'gauge', labelKey: 's_gameui' },
  { section: 'title', labelKey: 's_title' },
  { section: 'navi', labelKey: 's_navigator' },
  { section: 'mscostume', labelKey: 's_costume' },
  { section: 'msskin', labelKey: 's_mscolor' },
  { section: 'bgm', labelKey: 's_bgm' },
  { section: 'stickers', labelKey: 's_player_sticker' },
] as const
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon custom"></span>{{ t('s_customize') }}</p>
  </h2>

  <div class="box">
    <ul>
      <li v-for="item in MENU_ITEMS" :key="item.section" class="item">
        <RouterLink :to="`/Cards/Customize/${chipId}/${item.section}`" class="right-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t(item.labelKey) }}</p>
        </RouterLink>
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
