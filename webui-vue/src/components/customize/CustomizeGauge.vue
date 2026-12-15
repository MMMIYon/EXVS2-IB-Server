<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'
import SnowPager from '@/components/SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'
import { useImageZoomStore } from '@/stores/imageZoom'

interface GaugeRaw {
  ID?: number
  Id?: number
  Value: string
}

interface GaugeOption {
  id: number
  value: string
}

const props = defineProps<{
  profile: BasicProfileFull
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t } = useI18n()
const catalog = useCatalogStore()
const zoom = useImageZoomStore()

const PAGE_SIZE = 20
const gauges = ref<GaugeOption[]>([])
const filter = ref('')
const page = ref(1)
const initialId = ref(0)

const currentGaugeId = computed(() => props.profile.defaultGaugeDesignId ?? 0)
const currentImagePath = computed(() => `/images/customize/gauges/${currentGaugeId.value}.webp`)
const currentGaugeName = computed(() => {
  const found = gauges.value.find((g) => g.id === currentGaugeId.value)
  return found?.value || `Gauge ${currentGaugeId.value}`
})

const filtered = computed(() => {
  const kw = filter.value.trim().toLowerCase()
  if (!kw) return gauges.value
  return gauges.value.filter((g) => g.value.toLowerCase().includes(kw) || String(g.id).includes(kw))
})

const pageCount = computed(() => Math.max(1, Math.ceil(filtered.value.length / PAGE_SIZE)))
const paged = computed(() => filtered.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

function selectGauge(id: number) {
  props.profile.defaultGaugeDesignId = id
}

function revert() {
  props.profile.defaultGaugeDesignId = initialId.value
}

function reset() {
  props.profile.defaultGaugeDesignId = 0
}

onMounted(async () => {
  initialId.value = props.profile.defaultGaugeDesignId ?? 0
  const raw = (await catalog.load<GaugeRaw[]>('gauges').catch(() => [])) || []
  gauges.value = raw
    .map((x) => ({ id: x.ID ?? x.Id ?? 0, value: x.Value || '' }))
    .sort((a, b) => a.id - b.id)
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('battle_ui_settings') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="w40 mx-auto">
          <img
            class="item-icon-img w100"
            style="cursor: zoom-in"
            :src="currentImagePath"
            alt=""
            @click="zoom.open(currentImagePath, currentGaugeName)"
          />
        </div>
        <div class="mt-s ta-c">
          <span class="status-badge fz-xs mb-s">{{ t('marker_selected') }}</span>
        </div>
        <p class="prompt-area py-s mt-m ta-c">{{ currentGaugeName }}</p>
      </li>
      <li class="item pa-m">
        <button type="button" class="btn-base w100" :disabled="props.saving" @click="emit('save')">
          {{ t('s_save') }}
        </button>
      </li>
      <li class="item pa-m ds-fx">
        <div class="w50 pr-s">
          <button type="button" class="btn-base denial w100" @click="revert">{{ t('msg_revert') }}</button>
        </div>
        <div class="w50 pl-s">
          <button type="button" class="btn-base denial w100" @click="reset">{{ t('msg_reset') }}</button>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item pa-m">
        <input
          v-model="filter"
          type="text"
          class="input-txt"
          :placeholder="t('ui_search_placeholder')"
          @input="page = 1"
        />
      </li>
      <li v-for="gauge in paged" :key="gauge.id" class="item pa-m">
        <div class="ds-fx fx-va-c">
          <div class="w20">
            <img
              class="item-icon-img"
              style="cursor: zoom-in"
              :src="`/images/customize/gauges/${gauge.id}.webp`"
              alt=""
              loading="lazy"
              @click="zoom.open(`/images/customize/gauges/${gauge.id}.webp`, gauge.value)"
            />
          </div>
          <div class="w65 mx-ss">
            <p class="fz-s ellipsis prompt-area">{{ gauge.value }}</p>
          </div>
          <div class="w15 fx-item-c">
            <button type="button" class="btn-base" @click="selectGauge(gauge.id)">{{ t('msg_pick') }}</button>
          </div>
        </div>
      </li>
      <li v-if="pageCount > 1" class="item pt-m pb-s">
        <SnowPager v-model:page="page" :page-count="pageCount" />
      </li>
    </ul>
  </div>
</template>
