<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { NaviItemDto, NaviProfileDto } from '@/api/customize'
import { useCatalogStore } from '@/stores/catalog'
import { useImageZoomStore } from '@/stores/imageZoom'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface NavigatorCatalogItem extends LocalizedCatalogItem {
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  Seiyuu?: string
  SeiyuuJP?: string
  SeiyuuCN?: string
  Costumes?: LocalizedCatalogItem[]
}

interface NaviFamiliarityItem {
  Id: number
  Level: number
  MinimumPoint: number
}

const props = defineProps<{
  profile: NaviProfileDto
  saving?: boolean
}>()

const emit = defineEmits<{
  saveProfile: []
  saveCostumes: [navis: NaviItemDto[]]
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()
const zoom = useImageZoomStore()

const showCostume = ref(false)
const search = ref('')
const navigators = ref<NavigatorCatalogItem[]>([])
const familiarityList = ref<NaviFamiliarityItem[]>([])
const userNaviMap = ref<Map<number, NaviItemDto>>(new Map())

const snapUiId = ref(0)
const snapBattleId = ref(0)
const snapAdvise = ref(false)
const snapNotify = ref(false)
const snapCostumes = ref<Map<number, number>>(new Map())

function ensureUserNavi(id: number): NaviItemDto {
  let item = userNaviMap.value.get(id)
  if (!item) {
    item = { id, costumeId: 0, familiarity: 0 }
    userNaviMap.value.set(id, item)
  }
  return item
}

const currentNaviId = computed(() => props.profile.defaultUiNaviId ?? 0)
const currentNavCatalog = computed(() => navigators.value.find((n) => n.Id === currentNaviId.value))
const currentUserNavi = computed(() => userNaviMap.value.get(currentNaviId.value))
const currentCostumeId = computed(() => currentUserNavi.value?.costumeId ?? 0)

const currentCostumes = computed(() => currentNavCatalog.value?.Costumes ?? [])
const currentNaviName = computed(() => pickLocalizedValue(currentNavCatalog.value, locale.value) || `Navi ${currentNaviId.value}`)
const currentCostumeName = computed(() => {
  const c = currentCostumes.value.find((x) => x.Id === currentCostumeId.value)
  return c ? pickLocalizedValue(c, locale.value) : currentNaviName.value
})

const currentNaviImage = computed(() => `/images/character/navigators/${currentNaviId.value}_${currentCostumeId.value}.webp`)

const showNaviInBattle = computed({
  get: () => (props.profile.defaultBattleNaviId ?? 0) !== 0,
  set: (v: boolean) => {
    props.profile.defaultBattleNaviId = v ? currentNaviId.value : 0
  },
})

function masteryClass(points: number): string {
  let level = 0
  let bestMin = -1
  for (const item of familiarityList.value) {
    if (points >= item.MinimumPoint && item.MinimumPoint >= bestMin) {
      bestMin = item.MinimumPoint
      level = item.Level
    }
  }
  return level >= 99 ? 'master' : `hart${Math.min(level, 5)}`
}

const filteredNavis = computed(() => {
  const kw = search.value.trim().toLowerCase()
  if (!kw) return navigators.value
  return navigators.value.filter(
    (n) =>
      (n.Value || '').toLowerCase().includes(kw) ||
      (n.ValueJP || '').toLowerCase().includes(kw) ||
      (n.ValueCN || '').toLowerCase().includes(kw) ||
      (n.Series || '').toLowerCase().includes(kw) ||
      (n.SeriesJP || '').toLowerCase().includes(kw) ||
      (n.SeriesCN || '').toLowerCase().includes(kw) ||
      (n.Seiyuu || '').toLowerCase().includes(kw) ||
      (n.SeiyuuJP || '').toLowerCase().includes(kw) ||
      (n.SeiyuuCN || '').toLowerCase().includes(kw),
  )
})

function selectNavi(id: number) {
  props.profile.defaultUiNaviId = id
  if (props.profile.defaultBattleNaviId !== 0) {
    props.profile.defaultBattleNaviId = id
  }
}

function selectCostume(costumeId: number) {
  const entry = ensureUserNavi(currentNaviId.value)
  entry.costumeId = costumeId
}

function switchCostume(show: boolean) {
  showCostume.value = show
  emit('subViewChanged', show)
}

function revertNavi() {
  props.profile.defaultUiNaviId = snapUiId.value
  props.profile.defaultBattleNaviId = snapBattleId.value
  props.profile.battleNavAdviseFlag = snapAdvise.value
  props.profile.battleNavNotifyFlag = snapNotify.value
  for (const [id, cId] of snapCostumes.value.entries()) {
    const entry = userNaviMap.value.get(id)
    if (entry) entry.costumeId = cId
  }
}

function resetNavi() {
  props.profile.defaultUiNaviId = 0
  props.profile.defaultBattleNaviId = 0
  const entry = userNaviMap.value.get(currentNaviId.value)
  if (entry) entry.costumeId = 0
}

function handleSaveCostumes() {
  emit('saveCostumes', Array.from(userNaviMap.value.values()))
}

onMounted(async () => {
  snapUiId.value = props.profile.defaultUiNaviId ?? 0
  snapBattleId.value = props.profile.defaultBattleNaviId ?? 0
  snapAdvise.value = Boolean(props.profile.battleNavAdviseFlag)
  snapNotify.value = Boolean(props.profile.battleNavNotifyFlag)

  const map = new Map<number, NaviItemDto>()
  const snap = new Map<number, number>()
  for (const item of props.profile.userNavis || []) {
    map.set(item.id, { ...item })
    snap.set(item.id, item.costumeId)
  }
  userNaviMap.value = map
  snapCostumes.value = snap

  const [navCat, famCat] = await Promise.all([
    catalog.load<NavigatorCatalogItem[]>('navigators').catch(() => []),
    catalog.load<NaviFamiliarityItem[]>('naviFamiliarity').catch(() => []),
  ])
  navigators.value = (navCat || []).sort((a, b) => a.Id - b.Id)
  familiarityList.value = famCat || []
})
</script>

<template>
  <template v-if="!showCostume">
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('navi_settings') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <div class="w20 pos-rel">
              <img class="item-icon-img" :src="currentNaviImage" alt="" />
              <span class="mastery-navi" :class="masteryClass(currentUserNavi?.familiarity ?? 0)"></span>
            </div>
            <div class="w80 ml-s mr-ss">
              <div class="prompt-area pa-s">
                <p class="fz-s">{{ currentNaviName }}</p>
              </div>
              <div class="ds-fx fx-va-b fx-hz-s mt-s">
                <div class="w35">
                  <dl class="ds-fx fx-va-c">
                    <dt class="sub-caption fz-xs">{{ t('navi_remaining') }}</dt>
                    <dd class="ml-ss"><span>∞</span></dd>
                  </dl>
                </div>
              </div>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <div class="ds-fx">
            <button type="button" class="btn-base mr-ss w50" :disabled="props.saving" @click="emit('saveProfile')">
              {{ t('s_save') }}
            </button>
            <button type="button" class="btn-base ml-ss w50" @click="switchCostume(true)">
              {{ t('navi_change_costume') }}
            </button>
          </div>
        </li>

        <li class="item pa-m">
          <div class="ds-fx">
            <button type="button" class="btn-base denial mr-ss w50" @click="revertNavi">{{ t('msg_revert') }}</button>
            <button type="button" class="btn-base denial ml-ss w50" @click="resetNavi">{{ t('msg_reset') }}</button>
          </div>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s">{{ t('navi_battle_settings') }}</h4>
          <div class="ds-fx fx-va-c fx-hz-s">
            <div class="check-onoff w50 my-m">
              <label>
                <input v-model="showNaviInBattle" type="checkbox" />
                <span class="label"></span>
                <span class="label-txt fz-l mt-ss ml-s">{{ t('navi_show') }}</span>
              </label>
            </div>
          </div>
          <div class="ds-fx fx-va-c fx-hz-s">
            <div class="check-onoff w100">
              <label>
                <input v-model="props.profile.battleNavAdviseFlag" type="checkbox" />
                <span class="label"></span>
                <span class="label-txt fz-l mt-ss ml-s">{{ t('navi_advise') }}</span>
              </label>
            </div>
            <div class="check-onoff w100 ml-l-ng">
              <label>
                <input v-model="props.profile.battleNavNotifyFlag" type="checkbox" />
                <span class="label"></span>
                <span class="label-txt fz-l mt-ss ml-s">{{ t('navi_notify') }}</span>
              </label>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <input v-model="search" type="text" class="input-txt" :placeholder="t('ui_search_placeholder')" />
        </li>
        <li v-for="item in filteredNavis" :key="item.Id" class="item pa-m">
          <div v-if="item.Id === currentNaviId" class="ds-fx fx-hz-s pb-s">
            <span class="status-badge fz-xs w20">{{ t('marker_selected') }}</span>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w20 pos-rel">
              <img
                class="item-icon-img"
                :src="`/images/character/navigators/${item.Id}_${userNaviMap.get(item.Id)?.costumeId ?? 0}.webp`"
                alt=""
                loading="lazy"
              />
              <span class="mastery-navi" :class="masteryClass(userNaviMap.get(item.Id)?.familiarity ?? 0)"></span>
            </div>
            <div class="w65 mx-ss">
              <div class="prompt-area">
                <p class="fz-s ellipsis">{{ pickLocalizedValue(item, locale) }}</p>
              </div>
            </div>
            <div class="w15 fx-item-c">
              <button type="button" class="btn-base" @click="selectNavi(item.Id)">{{ t('msg_pick') }}</button>
            </div>
          </div>
        </li>
      </ul>
    </div>
  </template>

  <!-- 衣装変更 -->
  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('navi_costume_title') }}</p></h3>
      <ul>
        <li class="item pa-m ta-c">
          <div class="w40 mx-auto mb-s">
            <img
              class="w100"
              style="cursor: zoom-in"
              :src="currentNaviImage"
              alt=""
              @click="zoom.open(currentNaviImage, currentCostumeName)"
            />
          </div>
          <p class="costume-selected status-badge fz-s mb-ss">{{ t('marker_selected') }}</p>
          <div class="prompt-area pa-s">
            <p class="fz-s">{{ currentCostumeName }}</p>
          </div>
          <p class="fz-s mt-s">{{ t('navi_costume_note') }}</p>
        </li>
        <li class="item pa-m">
          <button type="button" class="btn-base w100" :disabled="props.saving" @click="handleSaveCostumes">
            {{ t('s_save') }}
          </button>
        </li>
        <li class="item pa-m ds-fx">
          <div class="w50 pr-s">
            <button type="button" class="btn-base denial w100" @click="revertNavi">{{ t('msg_revert') }}</button>
          </div>
          <div class="w50 pl-s">
            <button type="button" class="btn-base denial w100" @click="resetNavi">{{ t('msg_reset') }}</button>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li v-for="costume in currentCostumes" :key="costume.Id" class="item pa-m">
          <div class="ds-fx fx-va-c mt-m">
            <div class="w20 mr-ss pos-rel">
              <img class="item-icon-img" :src="`/images/character/navigators/${currentNaviId}_${costume.Id}.webp`" alt="" />
              <span class="mastery-navi" :class="masteryClass(currentUserNavi?.familiarity ?? 0)"></span>
            </div>
            <div class="w65 mx-ss">
              <div class="prompt-area">
                <p class="fz-s ellipsis">{{ pickLocalizedValue(costume, locale) }}</p>
              </div>
            </div>
            <div class="w15 fx-item-c">
              <button type="button" class="btn-base" @click="selectCostume(costume.Id)">{{ t('navi_switch') }}</button>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="switchCostume(false)">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>
</template>
