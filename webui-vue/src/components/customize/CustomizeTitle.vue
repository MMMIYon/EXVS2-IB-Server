<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'
import type { TitleDto } from '@/api/types'
import SnowPager from '@/components/SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'
import { useImageZoomStore } from '@/stores/imageZoom'

interface TitleCatalogItem {
  Id?: number
  ID?: number
  Value: string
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

const selectedSlot = ref(0)
const titleTab = ref<0 | 1>(0)
const filter = ref('')
const page = ref(1)
const titles = ref<Array<{ id: number; value: string }>>([])
const snapshot = ref<string>('')

function ensureTitle(slot: number): TitleDto {
  if (slot === 0) {
    if (!props.profile.defaultTitle) {
      props.profile.defaultTitle = { textId: 0, backgroundPartsId: 0, effectId: 0, ornamentId: 0, customText: '' }
    }
    return props.profile.defaultTitle
  }
  if (slot === 1) {
    if (!props.profile.subTitle1) {
      props.profile.subTitle1 = { textId: 0, backgroundPartsId: 0, effectId: 0, ornamentId: 0, customText: '' }
    }
    return props.profile.subTitle1
  }
  if (!props.profile.subTitle2) {
    props.profile.subTitle2 = { textId: 0, backgroundPartsId: 0, effectId: 0, ornamentId: 0, customText: '' }
  }
  return props.profile.subTitle2
}

const currentTitle = computed(() => ensureTitle(selectedSlot.value))
const currentImagePath = computed(() => `/images/player/title/${currentTitle.value.textId ?? 0}.webp`)
const currentTitleName = computed(() => {
  if (currentTitle.value.customText?.trim()) return currentTitle.value.customText
  const found = titles.value.find((x) => x.id === (currentTitle.value.textId ?? 0))
  return found?.value || `#${currentTitle.value.textId ?? 0}`
})

const filtered = computed(() => {
  const kw = filter.value.trim().toLowerCase()
  if (!kw) return titles.value
  return titles.value.filter((x) => x.value.toLowerCase().includes(kw) || String(x.id).includes(kw))
})

const pageCount = computed(() => Math.max(1, Math.ceil(filtered.value.length / PAGE_SIZE)))
const paged = computed(() => filtered.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

function selectTitle(id: number) {
  const target = ensureTitle(selectedSlot.value)
  target.textId = id
  target.customText = ''
}

function revert() {
  if (!snapshot.value) return
  const parsed = JSON.parse(snapshot.value) as {
    defaultTitle?: TitleDto
    subTitle1?: TitleDto
    subTitle2?: TitleDto
  }
  props.profile.defaultTitle = parsed.defaultTitle
  props.profile.subTitle1 = parsed.subTitle1
  props.profile.subTitle2 = parsed.subTitle2
}

function resetSlot() {
  const target = ensureTitle(selectedSlot.value)
  target.textId = 0
  target.customText = ''
}

onMounted(async () => {
  snapshot.value = JSON.stringify({
    defaultTitle: props.profile.defaultTitle,
    subTitle1: props.profile.subTitle1,
    subTitle2: props.profile.subTitle2,
  })
  const raw = (await catalog.load<TitleCatalogItem[]>('titles').catch(() => [])) || []
  titles.value = raw
    .map((x) => ({ id: x.Id ?? x.ID ?? 0, value: x.Value || '' }))
    .sort((a, b) => a.id - b.id)
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('title_settings') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="select-box">
          <select v-model.number="selectedSlot">
            <option class="select-option" :value="0">{{ t('title_slot_default') }}</option>
            <option class="select-option" :value="1">{{ t('title_slot_sub1') }}</option>
            <option class="select-option" :value="2">{{ t('title_slot_sub2') }}</option>
          </select>
        </div>
      </li>
      <li class="item pa-m">
        <div class="mt-s ta-c">
          <span class="status-badge fz-xs mb-s">{{ t('marker_selected') }}</span>
        </div>
        <div v-if="!currentTitle.customText?.trim()" class="w35 mx-auto">
          <img
            class="item-icon-img w100"
            style="cursor: zoom-in"
            :src="currentImagePath"
            alt=""
            @click="zoom.open(currentImagePath, currentTitleName)"
          />
        </div>
        <p class="prompt-area py-s mt-m ta-c">{{ currentTitleName }}</p>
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
          <button type="button" class="btn-base denial w100" @click="resetSlot">{{ t('msg_reset') }}</button>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item pa-m">
        <div class="segment-box fz-ss">
          <label :class="{ active: titleTab === 0 }" @click="titleTab = 0">
            <span class="label">{{ t('title_tab_text') }}</span>
          </label>
          <label :class="{ active: titleTab === 1 }" @click="titleTab = 1">
            <span class="label">{{ t('title_tab_custom') }}</span>
          </label>
        </div>
      </li>

      <template v-if="titleTab === 0">
        <li class="item pa-m">
          <input
            v-model="filter"
            type="text"
            class="input-txt"
            :placeholder="t('ui_search_placeholder')"
            @input="page = 1"
          />
        </li>
        <li v-for="title in paged" :key="title.id" class="item pa-m">
          <div v-if="(currentTitle.textId ?? 0) === title.id && !currentTitle.customText?.trim()" class="ds-fx fx-hz-s pb-s">
            <span class="status-badge fz-xs w20">{{ t('marker_selected') }}</span>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w35">
              <img
                class="item-icon-img"
                style="cursor: zoom-in"
                :src="`/images/player/title/${title.id}.webp`"
                alt=""
                loading="lazy"
                @click="zoom.open(`/images/player/title/${title.id}.webp`, title.value)"
              />
            </div>
            <p class="prompt-area mx-ss w50">{{ title.value }}</p>
            <div class="w15 fx-item-c">
              <button type="button" class="btn-base" @click="selectTitle(title.id)">{{ t('msg_pick') }}</button>
            </div>
          </div>
        </li>
        <li v-if="pageCount > 1" class="item pa-m">
          <SnowPager v-model:page="page" :page-count="pageCount" />
        </li>
      </template>

      <li v-else class="item pa-m">
        <input
          v-model="currentTitle.customText"
          type="text"
          class="input-txt"
          maxlength="12"
          :placeholder="t('title_custom_placeholder')"
        />
        <p class="pt-l pb-l fz-s mt-s">{{ t('title_custom_hint') }}</p>
      </li>
    </ul>
  </div>
</template>
