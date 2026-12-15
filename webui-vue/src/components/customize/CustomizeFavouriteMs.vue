<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { FavouriteMs } from '@/api/types'
import OfficialBgmPickerView, { type BgmCatalogItem } from '@/components/customize/OfficialBgmPickerView.vue'
import OfficialMobileSuitList, { type AggregatedMobileSuit } from '@/components/OfficialMobileSuitList.vue'
import { useCatalogStore } from '@/stores/catalog'
import { getCostClass, getMasteryClass, pickLocalizedValue } from '@/utils/gameFormat'

const props = defineProps<{
  favourites: FavouriteMs[]
  mobileSuits: AggregatedMobileSuit[]
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()

const MAX_FAVOURITE_MS = 18
const MAX_BGM_SLOTS = 10

const BURSTS = [
  { id: 0, css: 'ext', name: 'Extend' },
  { id: 1, css: 'fig', name: 'Fighting' },
  { id: 2, css: 'sho', name: 'Shooting' },
]

type ViewMode = 'list' | 'detail' | 'selectMs' | 'bgm' | 'bgmPicker'
const view = ref<ViewMode>('list')
const editingSlot = ref(0)
const showBurstPicker = ref(false)

const bgms = ref<BgmCatalogItem[]>([])
const bgmDraftMethod = ref(0)
const bgmDraftList = ref<number[]>([])
const activeBgmSlot = ref(0)

function slotLabel(slot: number): string {
  return slot === 0 ? '主偏好机体' : `偏好机体 ${slot + 1}`
}

function slotItem(slot: number): FavouriteMs | undefined {
  return props.favourites[slot]
}

function ensureSlot(slot: number): FavouriteMs {
  while (props.favourites.length <= slot) {
    props.favourites.push({
      msId: 0,
      gaugeDesignId: 0,
      bgmPlayingMethod: 0,
      bgmList: [],
      battleNaviId: 0,
      burstType: 0,
    })
  }
  return props.favourites[slot]
}

function msById(msId: number): AggregatedMobileSuit | undefined {
  return props.mobileSuits.find((m) => m.Id === msId)
}

function msName(msId: number): string {
  if (!msId) return '未设置机体'
  return pickLocalizedValue(msById(msId), locale.value) || `MS ${msId}`
}

function burstCss(burstType?: number): string {
  if (burstType === 1) return 'fig'
  if (burstType === 2) return 'sho'
  return 'ext'
}

function burstName(burstType?: number): string {
  if (burstType === 1) return 'Fighting'
  if (burstType === 2) return 'Shooting'
  return 'Extend'
}

function setView(next: ViewMode) {
  view.value = next
  emit('subViewChanged', next !== 'list')
}

function openSlotDetail(slot: number) {
  editingSlot.value = slot
  showBurstPicker.value = false
  ensureSlot(slot)
  setView('detail')
}

function backToList() {
  showBurstPicker.value = false
  setView('list')
}

function openSelectMs() {
  setView('selectMs')
}

function onSelectMs(msId: number) {
  const current = ensureSlot(editingSlot.value)
  current.msId = msId
  setView('detail')
  emit('save')
}

function clearCurrentSlot() {
  const current = ensureSlot(editingSlot.value)
  current.msId = 0
  current.bgmPlayingMethod = 0
  current.bgmList = []
  emit('save')
}

function selectBurst(id: number) {
  const current = ensureSlot(editingSlot.value)
  current.burstType = id
  showBurstPicker.value = false
  emit('save')
}

function openBgmView() {
  const current = ensureSlot(editingSlot.value)
  bgmDraftMethod.value = current.bgmPlayingMethod ?? 0
  bgmDraftList.value = [...(current.bgmList ?? [])]
  setView('bgm')
}

function cycleBgmMethod() {
  bgmDraftMethod.value = (bgmDraftMethod.value + 1) % 3
}

function bgmMethodLabel(m: number): string {
  if (m === 1) return '顺序播放'
  if (m === 2) return '随机播放'
  return '不设置（默认）'
}

function openBgmPicker(slotIdx: number) {
  activeBgmSlot.value = slotIdx
  setView('bgmPicker')
}

function pickBgm(bgmId: number) {
  if (activeBgmSlot.value < bgmDraftList.value.length) {
    bgmDraftList.value[activeBgmSlot.value] = bgmId
  } else {
    bgmDraftList.value.push(bgmId)
  }
  if (bgmDraftMethod.value === 0) {
    bgmDraftMethod.value = 2
  }
  setView('bgm')
}

function removeBgmSlot(slotIdx: number) {
  bgmDraftList.value.splice(slotIdx, 1)
  if (bgmDraftList.value.length === 0) {
    bgmDraftMethod.value = 0
  }
}

function saveBgm() {
  const current = ensureSlot(editingSlot.value)
  current.bgmPlayingMethod = bgmDraftMethod.value
  current.bgmList = [...bgmDraftList.value]
  emit('save')
  setView('detail')
}

function getBgmTitle(bgmId: number): string {
  const item = bgms.value.find((b) => b.Id === bgmId)
  return pickLocalizedValue(item, locale.value) || `BGM #${bgmId}`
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

const currentSlot = computed(() => ensureSlot(editingSlot.value))
const currentMs = computed(() => (currentSlot.value.msId > 0 ? msById(currentSlot.value.msId) : undefined))
const currentPickedBgmId = computed(() =>
  activeBgmSlot.value < bgmDraftList.value.length ? bgmDraftList.value[activeBgmSlot.value] : -1,
)

onMounted(async () => {
  bgms.value = (await catalog.load<BgmCatalogItem[]>('bgms').catch(() => [])) || []
})
</script>

<template>
  <!-- 18 槽位总览 -->
  <div v-if="view === 'list'" class="box">
    <h3><p>{{ t('favmssetting') }}</p></h3>
    <ul>
      <div class="ms-favorite-list ds-fx fx-wrap">
        <div
          v-for="slot in MAX_FAVOURITE_MS"
          :key="slot - 1"
          class="item pa-s"
          :class="{ 'has-data': (slotItem(slot - 1)?.msId ?? 0) > 0 }"
        >
          <p class="status-badge mt-s mb-ss fz-ss">{{ slotLabel(slot - 1) }}</p>
          <img
            :src="`/images/ms/icon/${slotItem(slot - 1)?.msId ?? 0}_0.webp`"
            :alt="(slotItem(slot - 1)?.msId ?? 0) > 0 ? msName(slotItem(slot - 1)!.msId) : ''"
            class="lazy item-icon-img"
            :class="{ 'no-image': !(slotItem(slot - 1)?.msId) }"
          />
          <button type="button" class="btn-base thin" @click="openSlotDetail(slot - 1)">修改</button>
        </div>
      </div>
      <div class="item px-m py-l"></div>
    </ul>
  </div>

  <!-- 单槽详情 -->
  <template v-else-if="view === 'detail'">
    <div class="box">
      <h3><p>设置偏好机体：{{ slotLabel(editingSlot) }}</p></h3>
      <ul>
        <div class="item pa-m">
          <div class="ds-fx fx-va-c mt-ss">
            <div class="w20 mr-ss">
              <img
                :src="`/images/ms/icon/${currentSlot.msId}_0.webp`"
                :alt="currentSlot.msId > 0 ? msName(currentSlot.msId) : ''"
                class="lazy item-icon-img"
                :class="{ 'no-image': currentSlot.msId === 0 }"
              />
              <span v-if="currentSlot.msId > 0" class="mastery" :class="getMasteryClass(currentMs?.masteryPoint ?? 0)"></span>
            </div>
            <div class="w80">
              <div v-if="currentSlot.msId > 0 && currentMs" class="ds-ib va-m" :class="getCostClass(currentMs.Cost)"></div>
              <div class="prompt-area">
                <p class="fz-s">{{ msName(currentSlot.msId) }}</p>
              </div>
              <div v-if="currentSlot.msId > 0 && currentMs" class="ta-r fz-l">
                {{ currentMs.totalBattleCount.toLocaleString() }}<span class="col-sub fz-s">战</span>
                {{ currentMs.winCount.toLocaleString() }}<span class="col-sub fz-s">胜</span>
                {{ (currentMs.winRate || 0).toFixed(1) }}<span class="col-sub fz-s">％</span>
              </div>
            </div>
          </div>
        </div>

        <div class="item pa-m ds-fx">
          <button type="button" class="btn-base mr-s" @click="openSelectMs">修改</button>
          <button v-if="currentSlot.msId > 0" type="button" class="btn-base denial ml-s" :disabled="props.saving" @click="clearCurrentSlot">
            解除
          </button>
        </div>
      </ul>
    </div>

    <div v-if="currentSlot.msId > 0" class="box">
      <h3><p>其他设置</p></h3>
      <ul>
        <div class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">EX-觉醒类型</h4>
          <div class="ds-fx fx-va-c">
            <div class="w85 mr-s">
              <span class="burst-img va-m" :class="burstCss(currentSlot.burstType)"></span>
              <span class="fz-m fw-b ml-ss">{{ burstName(currentSlot.burstType) }}</span>
            </div>
            <div class="w15">
              <a class="btn-base" href="#" @click.prevent="showBurstPicker = !showBurstPicker">修改</a>
            </div>
          </div>
          <div v-if="showBurstPicker" class="ds-fx fx-hz-c mt-m">
            <a
              v-for="b in BURSTS"
              :key="b.id"
              class="burst-pick mx-s"
              :class="{ active: currentSlot.burstType === b.id }"
              href="#"
              @click.prevent="selectBurst(b.id)"
            >
              <span class="burst-img va-m" :class="b.css"></span>
              <span class="fz-s">{{ b.name }}</span>
            </a>
          </div>
        </div>

        <div class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">BGM设置</h4>
          <div class="mx-auto pt-m">
            <button type="button" class="btn-base" @click="openBgmView">设置</button>
          </div>
        </div>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="backToList">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <!-- 全机体一览选择 -->
  <template v-else-if="view === 'selectMs'">
    <OfficialMobileSuitList :mobile-suits="props.mobileSuits" :selected-ms-id="currentSlot.msId" @select="onSelectMs" />
    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="setView('detail')">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <!-- 单机 BGM 设置 -->
  <template v-else-if="view === 'bgm'">
    <div class="box">
      <h3><p>对战BGM设置</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c mt-m">
            <div class="w20 mr-ss">
              <img :src="`/images/ms/icon/${currentSlot.msId}_0.webp`" class="lazy item-icon-img" alt="" />
            </div>
            <div class="w80">
              <span class="status-badge fz-xs">{{ slotLabel(editingSlot) }}</span>
              <div class="prompt-area"><p class="fz-s">{{ msName(currentSlot.msId) }}</p></div>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">播放设置</h4>
          <button
            type="button"
            class="btn-base mr-ss"
            :class="{ checked: bgmDraftMethod === 1, playback: bgmDraftMethod !== 0 }"
            @click="cycleBgmMethod"
          >
            <span>{{ bgmMethodLabel(bgmDraftMethod) }}</span>
          </button>
        </li>

        <li v-for="i in MAX_BGM_SLOTS" :key="i - 1" class="item pa-m">
          <div class="ds-fx fx-va-s mt-ss">
            <div class="w80">
              <button
                type="button"
                class="ta-l choose-btn btn-slot-bgm"
                :class="{
                  disabled: i - 1 > bgmDraftList.length,
                }"
                :disabled="i - 1 > bgmDraftList.length"
                @click="openBgmPicker(i - 1)"
              >
                <span class="mr-ss status-badge fz-xs">第{{ i }}首</span>
                <span class="status-badge fz-xs" :class="{ dsp_n: i - 1 >= bgmDraftList.length }">设置中</span>
                <span class="status-badge fz-xs unset" :class="{ dsp_n: i - 1 < bgmDraftList.length }">未设置</span>
                <div class="ds-fx fx-va-b" :class="{ dsp_n: i - 1 >= bgmDraftList.length }">
                  <span class="w5 fz-s col-sub mx-ss">♪</span>
                  <div class="w95">
                    <p class="fz-s prompt-area">{{ i - 1 < bgmDraftList.length ? getBgmTitle(bgmDraftList[i - 1]) : '' }}</p>
                    <p class="col-sub fz-ss">{{ i - 1 < bgmDraftList.length ? getBgmSeries(bgmDraftList[i - 1]) : '' }}</p>
                  </div>
                </div>
              </button>
            </div>
            <div class="w20 mr-ss">
              <button
                type="button"
                class="btn-base ml-ss"
                :class="{ disabled: i - 1 >= bgmDraftList.length }"
                :disabled="i - 1 >= bgmDraftList.length"
                @click="removeBgmSlot(i - 1)"
              >
                删除
              </button>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <button type="button" class="btn-base w100" :disabled="props.saving" @click="saveBgm">保存</button>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="setView('detail')">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <!-- BGM 全页选择（与机体一览选择一致的新页面） -->
  <OfficialBgmPickerView
    v-else-if="view === 'bgmPicker'"
    :bgms="bgms"
    :selected-bgm-id="currentPickedBgmId"
    @select="pickBgm"
    @cancel="setView('bgm')"
  />
</template>
