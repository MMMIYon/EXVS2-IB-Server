<script setup lang="ts">
import { useImageZoomStore } from '@/stores/imageZoom'

const zoom = useImageZoomStore()
</script>

<template>
  <div v-if="zoom.src" class="vue-zoom-overlay" @click="zoom.close()">
    <img :src="zoom.src" :alt="zoom.alt" class="vue-zoom-img" @click.stop />
  </div>
</template>

<style scoped>
.vue-zoom-overlay {
  position: fixed;
  inset: 0;
  z-index: 9998;
  background: rgba(0, 0, 0, 0.82);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.vue-zoom-img {
  max-width: 95vw;
  max-height: 92vh;
  object-fit: contain;
}
</style>
