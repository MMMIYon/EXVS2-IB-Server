<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import MenuGrid from './MenuGrid.vue'

const open = ref(false)
const route = useRoute()

watch(
  () => route.fullPath,
  () => {
    open.value = false
  },
)
</script>

<template>
  <div class="floating-menu-root">
    <button type="button" class="floating-menu-toggle" aria-label="menu" @click="open = true">
      <span class="floating-menu-toggle-icon"></span>
    </button>

    <div v-if="open" class="floating-menu-overlay" @click="open = false">
      <div class="floating-menu-panel" @click.stop>
        <button type="button" class="floating-menu-close" aria-label="close" @click="open = false">×</button>
        <MenuGrid variant="overlay" @item-click="open = false" />
      </div>
    </div>
  </div>
</template>
