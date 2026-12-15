<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const router = useRouter()
const toast = useToastStore()

const current = computed(() => toast.current)
const hasBackAction = computed(() => Boolean(current.value?.onBack || current.value?.backTo))

function closeCurrent() {
  if (!current.value) return
  toast.remove(current.value.id)
}

function handleBack() {
  const item = current.value
  if (!item) return
  toast.remove(item.id)
  if (item.onBack) {
    item.onBack()
  } else if (item.backTo) {
    router.push(item.backTo)
  }
}
</script>

<template>
  <div v-if="current" class="floating-menu-overlay vue-notify-overlay" @click="closeCurrent">
    <div class="floating-menu-panel vue-notify-panel" @click.stop>
      <button type="button" class="floating-menu-close" aria-label="close" @click="closeCurrent">×</button>
      <div class="vue-notify-body">
        <p class="vue-notify-msg">{{ current.text }}</p>
        <div class="vue-notify-actions">
          <button type="button" class="vue-notify-back" @click="hasBackAction ? handleBack() : closeCurrent()">
            {{ current.backLabel || t('s_back') }}
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.vue-notify-overlay {
  z-index: 9999;
}

.vue-notify-panel {
  width: 400px;
  max-width: 90vw;
  padding: 28px 20px 20px;
}

.vue-notify-body {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 18px;
}

.vue-notify-msg {
  margin: 0;
  color: #fff;
  font-size: 16px;
  font-weight: 700;
  line-height: 1.6;
  text-align: center;
  word-break: break-word;
}

.vue-notify-actions {
  display: flex;
  justify-content: center;
}

.vue-notify-back {
  background: transparent;
  border: none;
  padding: 4px 12px;
  color: #fff;
  font-size: 15px;
  cursor: pointer;
}

.vue-notify-back:hover {
  text-decoration: underline;
}
</style>
