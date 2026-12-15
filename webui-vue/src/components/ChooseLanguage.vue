<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { setAppLocale, SUPPORTED_LOCALES, type SupportedLocale } from '@/i18n'

const { locale } = useI18n()

const selected = computed({
  get: () => locale.value as SupportedLocale,
  set: (val: SupportedLocale) => setAppLocale(val),
})
</script>

<template>
  <select v-model="selected" class="official-lang-select" aria-label="Language">
    <option v-for="item in SUPPORTED_LOCALES" :key="item.code" :value="item.code">
      {{ item.label }}
    </option>
  </select>
</template>
