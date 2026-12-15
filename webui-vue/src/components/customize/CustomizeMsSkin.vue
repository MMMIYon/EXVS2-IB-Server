<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { MsSkillGroupDto } from '@/api/customize'
import SnowPager from '@/components/SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

interface MobileSuitWithSkins extends LocalizedCatalogItem {
  Pilot?: string
  PilotJP?: string
  PilotCN?: string
  Series?: string
  SeriesJP?: string
  SeriesCN?: string
  Skins?: LocalizedCatalogItem[]
}

const props = defineProps<{
  skillGroups: MsSkillGroupDto[]
  saving?: boolean
}>()

const emit = defineEmits<{
  save: [list: MsSkillGroupDto[]]
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()

const PAGE_SIZE = 20
const search = ref('')
const page = ref(1)
const editingMsId = ref(0)
const suitsWithSkins = ref<MobileSuitWithSkins[]>([])
const skillMap = ref<Map<number, MsSkillGroupDto>>(new Map())
const snapshot = ref<Map<number, number>>(new Map())

const filtered = computed(() => {
  const kw = search.value.trim().toLowerCase()
  if (!kw) return suitsWithSkins.value
  return suitsWithSkins.value.filter(
    (m) =>
      (m.Value || '').toLowerCase().includes(kw) ||
      (m.ValueJP || '').toLowerCase().includes(kw) ||
      (m.ValueCN || '').toLowerCase().includes(kw) ||
      (m.Pilot || '').toLowerCase().includes(kw) ||
      (m.PilotJP || '').toLowerCase().includes(kw) ||
      (m.PilotCN || '').toLowerCase().includes(kw) ||
      (m.Series || '').toLowerCase().includes(kw) ||
      (m.SeriesJP || '').toLowerCase().includes(kw) ||
      (m.SeriesCN || '').toLowerCase().includes(kw),
  )
})

const pageCount = computed(() => Math.max(1, Math.ceil(filtered.value.length / PAGE_SIZE)))
const paged = computed(() => filtered.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

const editingMs = computed(() => suitsWithSkins.value.find((m) => m.Id === editingMsId.value))
const currentSkinId = computed(() => skillMap.value.get(editingMsId.value)?.skinId ?? 0)

function openEditor(msId: number) {
  editingMsId.value = msId
  emit('subViewChanged', true)
}

function closeEditor() {
  editingMsId.value = 0
  emit('subViewChanged', false)
}

function selectSkin(msId: number, skinId: number) {
  let sg = skillMap.value.get(msId)
  if (!sg) {
    sg = { mstMobileSuitId: msId, msUsedNum: 0, costumeId: 0, skinId, triadBuddyPoint: 0 }
    skillMap.value.set(msId, sg)
  } else {
    sg.skinId = skinId
  }
}

function revert() {
  for (const [msId, sId] of snapshot.value.entries()) {
    const sg = skillMap.value.get(msId)
    if (sg) sg.skinId = sId
  }
}

function resetCurrent() {
  const sg = skillMap.value.get(editingMsId.value)
  if (sg) sg.skinId = 0
}

function handleSave() {
  const list = suitsWithSkins.value
    .map((ms) => skillMap.value.get(ms.Id))
    .filter((x): x is MsSkillGroupDto => Boolean(x))
  emit('save', list)
}

onMounted(async () => {
  const map = new Map<number, MsSkillGroupDto>()
  const snap = new Map<number, number>()
  for (const sg of props.skillGroups) {
    map.set(sg.mstMobileSuitId, { ...sg })
    snap.set(sg.mstMobileSuitId, sg.skinId ?? 0)
  }
  skillMap.value = map
  snapshot.value = snap

  const all = (await catalog.load<MobileSuitWithSkins[]>('mobileSuits').catch(() => [])) || []
  suitsWithSkins.value = all
    .filter((m) => m.Id > 0 && Array.isArray(m.Skins) && m.Skins.length > 1)
    .sort((a, b) => a.Id - b.Id)
})
</script>

<template>
  <div v-if="editingMsId === 0" class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('msskinsetting') }}</p>
      <span class="mx-auto sub-caption px-l fz-s">{{ t('msskinhint') }}</span>
    </h3>
    <ul>
      <li class="item pa-m">
        <input
          v-model="search"
          class="input-txt"
          :placeholder="t('msskin_search_placeholder')"
          @input="page = 1"
        />
      </li>
      <li v-for="ms in paged" :key="ms.Id" class="item pa-m">
        <div class="ds-fx fx-va-c">
          <div class="w20">
            <img
              class="item-icon-img"
              :src="`/images/ms/icon/${ms.Id}_${skillMap.get(ms.Id)?.skinId ?? 0}.webp`"
              alt=""
              loading="lazy"
            />
          </div>
          <div class="w65 mx-ss">
            <div class="prompt-area">
              <p class="fz-s ellipsis">{{ pickLocalizedValue(ms, locale) }}</p>
            </div>
          </div>
          <div class="w15 fx-item-c">
            <button type="button" class="btn-base" @click="openEditor(ms.Id)">{{ t('msg_change') }}</button>
          </div>
        </div>
      </li>
      <li v-if="pageCount > 1" class="item pa-m">
        <SnowPager v-model:page="page" :page-count="pageCount" />
      </li>
    </ul>
  </div>

  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ pickLocalizedValue(editingMs, locale) }}</p></h3>
      <ul>
        <li v-for="skin in editingMs?.Skins || []" :key="skin.Id" class="item pa-m">
          <div v-if="currentSkinId === skin.Id" class="ds-fx fx-hz-s pb-s">
            <span class="status-badge fz-xs w20">{{ t('marker_selected') }}</span>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w20">
              <img class="item-icon-img" :src="`/images/ms/skins/${editingMsId}_${skin.Id}.webp`" alt="" />
            </div>
            <div class="w65 mx-ss">
              <div class="prompt-area">
                <p class="fz-s ellipsis">{{ skin.Value }}</p>
              </div>
            </div>
            <div class="w15 fx-item-c">
              <button type="button" class="btn-base" @click="selectSkin(editingMsId, skin.Id)">{{ t('msg_pick') }}</button>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <button type="button" class="btn-base w100" :disabled="props.saving" @click="handleSave">{{ t('s_save') }}</button>
        </li>
        <li class="item pa-m ds-fx">
          <div class="w50 pr-s">
            <button type="button" class="btn-base denial w100" @click="revert">{{ t('msg_revert') }}</button>
          </div>
          <div class="w50 pl-s">
            <button type="button" class="btn-base denial w100" @click="resetCurrent">{{ t('msg_reset') }}</button>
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
