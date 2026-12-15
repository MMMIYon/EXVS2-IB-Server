<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'

const { t } = useI18n()
const route = useRoute()

const chipId = computed(() => encodeURIComponent(String(route.params.chipId || '')))

const MENU_ITEMS = [
  { section: 'name', labelKey: 's_username' },
  { section: 'favms', labelKey: 's_favorite' },
  { section: 'message', labelKey: 's_communication' },
  { section: 'training', labelKey: 's_training' },
  { section: 'quickstart', labelKey: 's_quickstart' },
  { section: 'radar', labelKey: 's_radar' },
  { section: 'marker', labelKey: 's_marker' },
  { section: 'replayconfig', labelKey: 's_replay_config' },
] as const
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon setting"></span>{{ t('s_basic_info') }}</p>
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
