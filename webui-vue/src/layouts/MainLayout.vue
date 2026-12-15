<script setup lang="ts">
import FloatingMenu from '@/components/FloatingMenu.vue'
import ImageZoomOverlay from '@/components/ImageZoomOverlay.vue'
import ToastContainer from '@/components/ToastContainer.vue'
</script>

<template>
  <div class="header">
    <h1>GUNDAM VS. MOBILE</h1>
  </div>

  <div class="wrap">
    <div class="gradation-ani"></div>
    <div class="content">
      <RouterView />
    </div>
    <div class="footer"></div>
  </div>

  <FloatingMenu />
  <ImageZoomOverlay />
  <ToastContainer />
</template>
