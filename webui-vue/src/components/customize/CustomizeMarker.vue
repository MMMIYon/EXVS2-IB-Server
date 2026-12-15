<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

const props = defineProps<{
  profile: BasicProfileFull
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()
const markers = ref<LocalizedCatalogItem[]>([])

onMounted(async () => {
  markers.value = (await catalog.load<LocalizedCatalogItem[]>('lockOnMarkers').catch(() => [])) || []
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('marker_style_settings') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <p>{{ t('marker_style_intro') }}</p>
      </li>
      <li v-for="marker in markers" :key="marker.Id" class="item pa-m">
        <p class="ta-c w20">
          <span v-if="props.profile.markerColorId === marker.Id" class="status-badge fz-xs px-m">
            {{ t('marker_selected') }}
          </span>
        </p>
        <div class="ds-fx fx-va-c">
          <div class="w20">
            <p class="ta-c fz-xs">{{ pickLocalizedValue(marker, locale) }}</p>
          </div>
          <div class="w55 prompt-area">
            <div class="mx-auto w90">
              <img class="marker-row-img" :src="`/images/ui/marker/marker_color${marker.Id}.png`" alt="" />
            </div>
          </div>
          <div class="w20">
            <button type="button" class="btn-base fz-xs" @click="props.profile.markerColorId = marker.Id">
              {{ t('marker_set') }}
            </button>
          </div>
        </div>
      </li>
      <li class="item pa-m">
        <p>{{ t('marker_style_note') }}</p>
      </li>
      <li class="item pa-m">
        <button type="button" class="btn-base" :disabled="props.saving" @click="emit('save')">
          {{ t('s_save') }}
        </button>
      </li>
    </ul>
  </div>
</template>
