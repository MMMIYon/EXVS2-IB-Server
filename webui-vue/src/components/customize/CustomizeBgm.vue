<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'
import type { FavouriteMs } from '@/api/types'
import OfficialBgmPickerView, { type BgmCatalogItem } from '@/components/customize/OfficialBgmPickerView.vue'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue } from '@/utils/gameFormat'

const props = defineProps<{
  profile: BasicProfileFull
  favourites: FavouriteMs[]
  saving?: boolean
}>()

const emit = defineEmits<{
  saveProfile: []
  saveFavourites: []
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()

const BGM_SLOTS = 10

const bgms = ref<BgmCatalogItem[]>([])
const editingTarget = ref<number | null>(null) // null=总览, -1=共通BGM, 0..17=偏好机体槽位
const draftMethod = ref(0)
const draftList = ref<number[]>([])
const snapshotMethod = ref(0)
const snapshotList = ref<number[]>([])

const pickingSlot = ref<number | null>(null)

function favSlotLabel(idx: number): string {
  return idx === 0 ? '主偏好机体' : `偏好机体 ${idx + 1}`
}

function getBgmTitle(bgmId: number): string {
  const found = bgms.value.find((b) => b.Id === bgmId)
  return pickLocalizedValue(found, locale.value) || `BGM #${bgmId}`
}

function getBgmSeries(bgmId: number): string {
  const item = bgms.value.find((b) => b.Id === bgmId)
  if (!item) return ''
  switch (locale.value) {
    case 'ja':
      return item.SeriesJP || item.Series || ''
    case 'zh-Hans':
      return item.SeriesCN || item.Series || ''
    case 'zh-Hant':
      return item.SeriesTC || item.Series || ''
    case 'zh-Hant-TW':
      return item.SeriesTC2 || item.Series || ''
    default:
      return item.Series || ''
  }
}

const editorImagePath = computed(() => {
  if (editingTarget.value === null || editingTarget.value < 0) return '/images/ms/icon/0_0.webp'
  const msId = props.favourites[editingTarget.value]?.msId ?? 0
  return `/images/ms/icon/${msId}_0.webp`
})

const editorBadge = computed(() => {
  if (editingTarget.value === null || editingTarget.value < 0) return t('bgm_common_section')
  return favSlotLabel(editingTarget.value)
})

const currentPickerBgmId = computed(() =>
  pickingSlot.value !== null && pickingSlot.value < draftList.value.length
    ? draftList.value[pickingSlot.value]
    : -1,
)

function openEditor(target: number) {
  editingTarget.value = target
  pickingSlot.value = null
  if (target < 0) {
    draftMethod.value = props.profile.defaultBgmPlayingMethod ?? 0
    draftList.value = [...(props.profile.defaultBgmList ?? [])]
  } else {
    const fav = props.favourites[target]
    draftMethod.value = fav?.bgmPlayingMethod ?? 0
    draftList.value = [...(fav?.bgmList ?? [])]
  }
  snapshotMethod.value = draftMethod.value
  snapshotList.value = [...draftList.value]
  emit('subViewChanged', true)
  window.scrollTo(0, 0)
}

function closeEditor() {
  editingTarget.value = null
  pickingSlot.value = null
  emit('subViewChanged', false)
  window.scrollTo(0, 0)
}

function openPicker(slot: number) {
  pickingSlot.value = slot
  window.scrollTo(0, 0)
}

function closePicker() {
  pickingSlot.value = null
  window.scrollTo(0, 0)
}

function pickBgm(bgmId: number) {
  if (pickingSlot.value === null) return
  if (pickingSlot.value < draftList.value.length) {
    draftList.value[pickingSlot.value] = bgmId
  } else {
    draftList.value.push(bgmId)
  }
  if (draftMethod.value === 0) draftMethod.value = 2
  closePicker()
}

function removeSlot(slot: number) {
  draftList.value.splice(slot, 1)
  if (draftList.value.length === 0) draftMethod.value = 0
}

function revertEditor() {
  draftMethod.value = snapshotMethod.value
  draftList.value = [...snapshotList.value]
}

function resetEditor() {
  draftMethod.value = 0
  draftList.value = []
}

function saveEditor() {
  if (editingTarget.value === null) return
  if (editingTarget.value < 0) {
    props.profile.defaultBgmPlayingMethod = draftMethod.value
    props.profile.defaultBgmList = [...draftList.value]
    emit('saveProfile')
  } else {
    const fav = props.favourites[editingTarget.value]
    if (fav) {
      fav.bgmPlayingMethod = draftMethod.value
      fav.bgmList = [...draftList.value]
      emit('saveFavourites')
    }
  }
}

onMounted(async () => {
  bgms.value = (await catalog.load<BgmCatalogItem[]>('bgms').catch(() => [])) || []
})
</script>

<template>
  <template v-if="editingTarget === null">
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('battle_bgm_settings') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="check-onoff pb-s">
            <label>
              <input v-model="props.profile.bgmSafeMode" type="checkbox" @change="emit('saveProfile')" />
              <span class="label"></span>
              <span class="label-txt fz-l mt-ss ml-s">{{ t('bgm_safe_mode') }}</span>
            </label>
          </div>
          <p class="mb-l fz-s">{{ t('bgm_live_note') }}</p>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <div class="ta-c">
            <span class="sub-caption px-l my-s fz-s">{{ t('bgm_fav_section') }}</span>
          </div>
        </li>
        <div class="ms-favorite-list ds-fx fx-wrap">
          <li
            v-for="idx in 18"
            :key="idx - 1"
            class="item pa-s"
            :class="{ disabled: !(props.favourites[idx - 1]?.msId) }"
          >
            <p class="status-badge mt-s mb-ss fz-ss">{{ favSlotLabel(idx - 1) }}</p>
            <img
              class="item-icon-img"
              :src="`/images/ms/icon/${props.favourites[idx - 1]?.msId || 0}_0.webp`"
              alt=""
            />
            <button
              type="button"
              class="btn-base thin"
              :disabled="!(props.favourites[idx - 1]?.msId)"
              @click="openEditor(idx - 1)"
            >
              {{ t('msg_change') }}
            </button>
          </li>
        </div>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <h4 class="ds-b w85 mx-auto sub-caption fz-s mb-l">{{ t('bgm_common_section') }}</h4>
          <button type="button" class="btn-base" @click="openEditor(-1)">{{ t('msg_change') }}</button>
        </li>
      </ul>
    </div>
  </template>

  <!-- BGM 全页选择（与偏好机体选择机体一致的新页面） -->
  <OfficialBgmPickerView
    v-else-if="pickingSlot !== null"
    :bgms="bgms"
    :selected-bgm-id="currentPickerBgmId"
    @select="pickBgm"
    @cancel="closePicker"
  />

  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('battle_bgm_settings') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c mt-m">
            <div class="w20 mr-ss">
              <img class="item-icon-img" :src="editorImagePath" alt="" />
            </div>
            <div class="w80">
              <span class="status-badge fz-xs">{{ editorBadge }}</span>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">{{ t('bgmplaytype') }}</h4>
          <div class="select-box">
            <select v-model.number="draftMethod">
              <option class="select-option" :value="0">{{ t('bgmtype_None') }}</option>
              <option class="select-option" :value="1">{{ t('bgmtype_Sequential') }}</option>
              <option class="select-option" :value="2">{{ t('bgmtype_Random') }}</option>
            </select>
          </div>
        </li>

        <li v-for="i in BGM_SLOTS" :key="i - 1" class="item pa-m">
          <div class="ds-fx fx-va-s mt-ss">
            <div class="w80">
              <button
                type="button"
                class="ta-l choose-btn btn-slot-bgm"
                :class="{ selected: i - 1 < draftList.length, disabled: i - 1 > draftList.length }"
                :disabled="i - 1 > draftList.length"
                @click="openPicker(i - 1)"
              >
                <span class="status-badge fz-xs mr-ss">第{{ i }}首</span>
                <span class="status-badge fz-xs" :class="{ dsp_n: i - 1 >= draftList.length }">{{ t('marker_selected') }}</span>
                <span class="status-badge fz-xs unset" :class="{ dsp_n: i - 1 < draftList.length }">{{ t('bgm_unset') }}</span>
                <div v-if="i - 1 < draftList.length" class="ds-fx fx-va-b">
                  <span class="w5 fz-s col-sub mx-ss">♪</span>
                  <div class="w95">
                    <p class="fz-s prompt-area">{{ getBgmTitle(draftList[i - 1]) }}</p>
                    <p class="col-sub fz-ss">{{ getBgmSeries(draftList[i - 1]) }}</p>
                  </div>
                </div>
              </button>
            </div>
            <div class="w20 mr-ss">
              <button
                type="button"
                class="btn-base ml-ss"
                :class="{ disabled: i - 1 >= draftList.length }"
                :disabled="i - 1 >= draftList.length"
                @click="removeSlot(i - 1)"
              >
                {{ t('bgm_delete') }}
              </button>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <button type="button" class="btn-base w100" :disabled="props.saving" @click="saveEditor">{{ t('s_save') }}</button>
        </li>
        <li class="item pa-m ds-fx">
          <div class="w50 pr-s">
            <button type="button" class="btn-base denial w100" @click="revertEditor">{{ t('msg_revert') }}</button>
          </div>
          <div class="w50 pl-s">
            <button type="button" class="btn-base denial w100" @click="resetEditor">{{ t('msg_reset') }}</button>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="closeEditor">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>
</template>
