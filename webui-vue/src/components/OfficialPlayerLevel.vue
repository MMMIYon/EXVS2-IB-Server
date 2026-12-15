<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    playerLevelId?: number
    badgeId?: number
    extraClass?: string
  }>(),
  {
    playerLevelId: 1,
    badgeId: 0,
    extraClass: '',
  },
)

const plateImage = computed(() => {
  const lv = Math.min(Math.max(Math.trunc(Number(props.playerLevelId) || 1), 1), 1000)
  return `/images/player/level/${lv}.webp`
})
const badgeImage = computed(() => {
  const b = Math.min(Math.max(Math.trunc(Number(props.badgeId) || 0), 0), 53)
  return `/images/player/badge/${b}.webp`
})
</script>

<template>
  <div class="official-plv" :class="props.extraClass" style="padding-bottom: 0%">
    <img class="official-plv-plate" :src="plateImage" alt="" />
    <img class="official-plv-badge" :src="badgeImage" alt="" />
  </div>
</template>
