<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'

const props = defineProps<{
  profile: BasicProfileFull
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t } = useI18n()

const radar = computed({
  get: () => (props.profile.isFixedRadar ? '1' : '0'),
  set: (v: string) => {
    props.profile.isFixedRadar = v === '1'
  },
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('radar_display_settings') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="select-box">
          <select v-model="radar">
            <option class="select-option" value="0">{{ t('radar_rotate') }}</option>
            <option class="select-option" value="1">{{ t('radar_fixed') }}</option>
          </select>
        </div>
      </li>
      <li class="item pa-m">
        <button type="button" class="btn-base" :disabled="props.saving" @click="emit('save')">
          {{ t('s_save') }}
        </button>
      </li>
    </ul>
  </div>
</template>
