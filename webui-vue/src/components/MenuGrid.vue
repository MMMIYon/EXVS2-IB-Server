<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { HOME_MENU_ENTRIES, TOP_PAGE_ENTRY } from '@/constants/menu'

const props = withDefaults(
  defineProps<{
    variant?: 'home' | 'overlay'
  }>(),
  { variant: 'home' },
)

const emit = defineEmits<{
  itemClick: []
}>()

const { t } = useI18n()

const COLUMNS = 4
const fillerCount = computed(() => (COLUMNS - ((HOME_MENU_ENTRIES.length + 1) % COLUMNS)) % COLUMNS)
</script>

<template>
  <ul v-if="props.variant === 'overlay'" class="popup-menu">
    <li v-for="entry in HOME_MENU_ENTRIES" :key="entry.to">
      <RouterLink :to="entry.to" @click="emit('itemClick')">
        <span class="category-icon2" :class="entry.icon"></span>
        <p>{{ t(entry.labelKey) }}</p>
      </RouterLink>
    </li>

    <li v-for="i in fillerCount" :key="`filler-${i}`" class="invisible">
      <a href="#" @click.prevent></a>
    </li>

    <li class="top-page-cell">
      <RouterLink :to="TOP_PAGE_ENTRY.to" @click="emit('itemClick')">
        <span class="category-icon2" :class="TOP_PAGE_ENTRY.icon"></span>
        <p>{{ t(TOP_PAGE_ENTRY.labelKey) }}</p>
      </RouterLink>
    </li>
  </ul>

  <ul v-else class="popup-menu pt-m home-menu">
    <li v-for="entry in HOME_MENU_ENTRIES" :key="entry.to">
      <RouterLink :to="entry.to">
        <span class="category-icon2" :class="entry.icon"></span>
        <p>{{ t(entry.labelKey) }}</p>
      </RouterLink>
    </li>
  </ul>
</template>

<style scoped>
/* site-nav.css 中 .popup-menu.home-menu 的 padding: 8px 6px !important 会覆盖 .pt-m，
   导致第一行按钮挡住 .box > ul::before 的 CONTENT 分割图（top: 4px, height ~8px）。
   这里恢复顶部留白，让 CONTENT 图完整露出。 */
ul.popup-menu.home-menu {
  padding-top: 20px !important;
}
</style>
