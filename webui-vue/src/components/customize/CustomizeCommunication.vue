<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import SnowPager from '@/components/SnowPager.vue'
import { useCatalogStore } from '@/stores/catalog'

export interface CustomMessageDto {
  messageText: string
  uniqueMessageId: number
}

export interface CustomMessageGroupDto {
  startMessage: CustomMessageDto
  upMessage: CustomMessageDto
  downMessage: CustomMessageDto
  leftMessage: CustomMessageDto
  rightMessage: CustomMessageDto
  endMessage: CustomMessageDto
}

export interface CustomMessageGroupSettingDto {
  messagePosition: number
  allowReceiveMessage: boolean
  commandMessageAutoFlag: boolean
  playingStampFlag: boolean
  soloGroup: CustomMessageGroupDto
  teamGroup: CustomMessageGroupDto
  instantTeamGroup: CustomMessageGroupDto
  soloSets: CustomMessageGroupDto[]
  teamSets: CustomMessageGroupDto[]
  instantTeamSets: CustomMessageGroupDto[]
  soloSetIndex: number
  teamSetIndex: number
  instantTeamSetIndex: number
}

interface MessageTemplatesData {
  OpenTemplates?: string[]
  BattleTemplates?: string[]
  ResultTemplates?: string[]
  EndTemplates?: string[]
}

interface StampCatalogItem {
  ID?: number
  Id?: number
  Value: string
}

interface StampOption {
  id: number
  value: string
}

const STAMP_OFFSET = 10000

function toWireStampId(jsonStampId: number): number {
  if (jsonStampId > 1 && jsonStampId < STAMP_OFFSET) {
    return jsonStampId + STAMP_OFFSET
  }
  return jsonStampId
}

const props = defineProps<{
  setting: CustomMessageGroupSettingDto
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
  subViewChanged: [hidden: boolean]
}>()

const { t } = useI18n()
const catalog = useCatalogStore()

type ViewMode = 'top' | 'team' | 'instant' | 'solo' | 'detail'
type DetailKind = 'directions' | 'start' | 'end'
type DirectionKey = 'upMessage' | 'downMessage' | 'leftMessage' | 'rightMessage'

const STAMP_PAGE_SIZE = 20

const view = ref<ViewMode>('top')
const modeView = ref<'team' | 'instant' | 'solo'>('team')
const manualTab = ref(false)
const setIndex = ref(0)
const detailKind = ref<DetailKind>('directions')
const focusedDir = ref<DirectionKey>('upMessage')
const detailTab = ref<0 | 1 | 2>(0)
const directText = ref('')
const stampFilter = ref('')
const stampPage = ref(1)
const snapshot = ref<string>('')

const templates = ref<MessageTemplatesData>({})
const stamps = ref<StampOption[]>([])

const displayValue = computed({
  get: () => (props.setting.allowReceiveMessage ? '1' : '0'),
  set: (v: string) => {
    props.setting.allowReceiveMessage = v === '1'
  },
})

const sendValue = computed({
  get: () => (props.setting.commandMessageAutoFlag ? '1' : '0'),
  set: (v: string) => {
    props.setting.commandMessageAutoFlag = v === '1'
  },
})

const stampValue = computed({
  get: () => (props.setting.playingStampFlag ? '1' : '0'),
  set: (v: string) => {
    props.setting.playingStampFlag = v === '1'
  },
})

function emptyMsg(): CustomMessageDto {
  return { messageText: '', uniqueMessageId: 0 }
}

function emptyGroup(): CustomMessageGroupDto {
  return {
    startMessage: emptyMsg(),
    upMessage: emptyMsg(),
    downMessage: emptyMsg(),
    leftMessage: emptyMsg(),
    rightMessage: emptyMsg(),
    endMessage: emptyMsg(),
  }
}

function normalizeGroup(g?: Partial<CustomMessageGroupDto>): CustomMessageGroupDto {
  return {
    startMessage: g?.startMessage ? { ...emptyMsg(), ...g.startMessage } : emptyMsg(),
    upMessage: g?.upMessage ? { ...emptyMsg(), ...g.upMessage } : emptyMsg(),
    downMessage: g?.downMessage ? { ...emptyMsg(), ...g.downMessage } : emptyMsg(),
    leftMessage: g?.leftMessage ? { ...emptyMsg(), ...g.leftMessage } : emptyMsg(),
    rightMessage: g?.rightMessage ? { ...emptyMsg(), ...g.rightMessage } : emptyMsg(),
    endMessage: g?.endMessage ? { ...emptyMsg(), ...g.endMessage } : emptyMsg(),
  }
}

function ensureSets(mode: 'team' | 'instant' | 'solo'): CustomMessageGroupDto[] {
  const key = mode === 'team' ? 'teamSets' : mode === 'instant' ? 'instantTeamSets' : 'soloSets'
  const baseKey = mode === 'team' ? 'teamGroup' : mode === 'instant' ? 'instantTeamGroup' : 'soloGroup'
  if (!Array.isArray(props.setting[key])) {
    props.setting[key] = []
  }
  while (props.setting[key].length < 3) {
    props.setting[key].push(
      props.setting[key].length === 0 ? normalizeGroup(props.setting[baseKey]) : emptyGroup(),
    )
  }
  return props.setting[key]
}

function getActiveSetIndex(mode: 'team' | 'instant' | 'solo'): number {
  if (mode === 'team') return props.setting.teamSetIndex ?? 0
  if (mode === 'instant') return props.setting.instantTeamSetIndex ?? 0
  return props.setting.soloSetIndex ?? 0
}

function syncActiveGroupToSetting() {
  const sets = ensureSets(modeView.value)
  const activeIdx = Math.min(2, Math.max(0, getActiveSetIndex(modeView.value)))
  const activeGroup = sets[activeIdx] || sets[0]
  if (modeView.value === 'team') {
    props.setting.teamGroup = activeGroup
  } else if (modeView.value === 'instant') {
    props.setting.instantTeamGroup = activeGroup
  } else {
    props.setting.soloGroup = activeGroup
  }
}

function applyActiveSet() {
  const idx = Math.min(2, Math.max(0, setIndex.value))
  if (modeView.value === 'team') props.setting.teamSetIndex = idx
  else if (modeView.value === 'instant') props.setting.instantTeamSetIndex = idx
  else props.setting.soloSetIndex = idx
  syncActiveGroupToSetting()
}

const currentGroup = computed<CustomMessageGroupDto>(() => {
  const sets = ensureSets(modeView.value)
  const idx = Math.min(sets.length - 1, Math.max(0, setIndex.value))
  return sets[idx]
})

const currentGroupTitle = computed(() => {
  if (modeView.value === 'team') return t('communicationmessage_team')
  if (modeView.value === 'instant') return t('communicationmessage_instant_team')
  return t('communicationmessage_solo')
})

const setLabel = computed(() => `${t('msg_set_label')} ${setIndex.value + 1}`)

const detailKindLabel = computed(() => {
  if (detailKind.value === 'start') return t('communicationmessage_prebattle')
  if (detailKind.value === 'end') return t('communicationmessage_postbattle')
  return t('communicationmessage_inbattle')
})

const directions = computed<Array<{ key: DirectionKey; css: string; msg: CustomMessageDto }>>(() => [
  { key: 'upMessage', css: 'up', msg: currentGroup.value.upMessage },
  { key: 'downMessage', css: 'down', msg: currentGroup.value.downMessage },
  { key: 'leftMessage', css: 'left', msg: currentGroup.value.leftMessage },
  { key: 'rightMessage', css: 'right', msg: currentGroup.value.rightMessage },
])

const activeMessage = computed<CustomMessageDto>(() => {
  if (detailKind.value === 'start') return currentGroup.value.startMessage
  if (detailKind.value === 'end') return currentGroup.value.endMessage
  return currentGroup.value[focusedDir.value]
})

const selectableTemplates = computed(() => {
  if (detailKind.value === 'start') return templates.value.OpenTemplates || []
  if (detailKind.value === 'end') return templates.value.ResultTemplates || templates.value.EndTemplates || []
  return templates.value.BattleTemplates || []
})

const filteredStamps = computed(() => {
  const kw = stampFilter.value.trim().toLowerCase()
  const base = stamps.value
  if (!kw) return base
  return base.filter((s) => (s.value || '').toLowerCase().includes(kw) || String(s.id).includes(kw))
})

const stampPageCount = computed(() => Math.max(1, Math.ceil(filteredStamps.value.length / STAMP_PAGE_SIZE)))
const pagedStamps = computed(() =>
  filteredStamps.value.slice((stampPage.value - 1) * STAMP_PAGE_SIZE, stampPage.value * STAMP_PAGE_SIZE),
)

function textOrDash(text?: string): string {
  return text && text.trim() ? text : '—'
}

function switchView(next: ViewMode) {
  if (next === 'team' || next === 'instant' || next === 'solo') {
    modeView.value = next
    setIndex.value = getActiveSetIndex(next)
  }
  view.value = next
  detailTab.value = 0
  emit('subViewChanged', next !== 'top')
  window.scrollTo(0, 0)
}

function openDetail(kind: DetailKind, dir: DirectionKey = 'upMessage') {
  detailKind.value = kind
  focusedDir.value = dir
  detailTab.value = 0
  snapshot.value = JSON.stringify(currentGroup.value)
  directText.value = activeMessage.value.messageText || ''
  view.value = 'detail'
  emit('subViewChanged', true)
  window.scrollTo(0, 0)
}

function focusDirection(dir: DirectionKey) {
  focusedDir.value = dir
  directText.value = currentGroup.value[dir].messageText || ''
}

function applyTemplate(text: string) {
  activeMessage.value.messageText = text
  activeMessage.value.uniqueMessageId = 1
}

function applyDirectText() {
  activeMessage.value.messageText = directText.value.slice(0, 40)
  activeMessage.value.uniqueMessageId = 1
}

function applyStamp(stampId: number) {
  activeMessage.value.uniqueMessageId = stampId
  if (stampId <= 1) {
    activeMessage.value.messageText = directText.value.slice(0, 40)
  } else {
    // 与原 Blazor 一致：使用贴纸时清空文字，避免显示多余文字或短横线
    activeMessage.value.messageText = ''
  }
}

function revertDetail() {
  if (!snapshot.value) return
  const parsed = JSON.parse(snapshot.value) as CustomMessageGroupDto
  Object.assign(currentGroup.value.startMessage, parsed.startMessage)
  Object.assign(currentGroup.value.upMessage, parsed.upMessage)
  Object.assign(currentGroup.value.downMessage, parsed.downMessage)
  Object.assign(currentGroup.value.leftMessage, parsed.leftMessage)
  Object.assign(currentGroup.value.rightMessage, parsed.rightMessage)
  Object.assign(currentGroup.value.endMessage, parsed.endMessage)
}

function resetDetail() {
  if (detailKind.value === 'start') {
    currentGroup.value.startMessage.uniqueMessageId = 0
    currentGroup.value.startMessage.messageText = ''
  } else if (detailKind.value === 'end') {
    currentGroup.value.endMessage.uniqueMessageId = 0
    currentGroup.value.endMessage.messageText = ''
  } else {
    for (const dir of directions.value) {
      dir.msg.uniqueMessageId = 0
      dir.msg.messageText = ''
    }
  }
}

function decideDetail() {
  syncActiveGroupToSetting()
  emit('save')
  view.value = modeView.value
  emit('subViewChanged', true)
  window.scrollTo(0, 0)
}

function handleSave() {
  syncActiveGroupToSetting()
  emit('save')
}

onMounted(async () => {
  const [tpl, st] = await Promise.all([
    catalog.load<MessageTemplatesData>('messageTemplates').catch(() => ({})),
    catalog.load<StampCatalogItem[]>('stamps').catch(() => []),
  ])
  templates.value = tpl || {}
  const map = new Map<number, StampOption>()
  for (const item of st || []) {
    const rawId = item.ID ?? item.Id ?? 0
    if (rawId <= 1) continue
    const wireId = toWireStampId(rawId)
    if (!map.has(wireId)) {
      map.set(wireId, { id: wireId, value: item.Value || '' })
    }
  }
  stamps.value = Array.from(map.values()).sort((a, b) => a.id - b.id)
})
</script>

<template>
  <!-- 顶层：4 项下拉 + 3 模式入口 -->
  <template v-if="view === 'top'">
    <div class="box">
      <h3 class="col-stand fw-b">{{ t('communicationmessage_position') }}</h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box mt-s">
            <select v-model.number="props.setting.messagePosition">
              <option :value="0">{{ t('communicationmessage_position_type_center') }}</option>
              <option :value="1">{{ t('communicationmessage_position_type_left_bottom') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3 class="col-stand fw-b">{{ t('msg_display_title') }}</h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box mt-s">
            <select v-model="displayValue">
              <option value="1">{{ t('msg_on') }}</option>
              <option value="0">{{ t('msg_off') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3 class="col-stand fw-b">{{ t('msg_send_title') }}</h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box mt-s">
            <select v-model="sendValue">
              <option value="1">{{ t('msg_send_auto') }}</option>
              <option value="0">{{ t('msg_send_manual') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3 class="col-stand fw-b">{{ t('msg_stamp_title') }}</h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box mt-s">
            <select v-model="stampValue">
              <option value="1">{{ t('msg_on') }}</option>
              <option value="0">{{ t('msg_off') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3 class="col-stand fw-b">{{ t('msg_edit_title') }}</h3>
      <ul>
        <li class="item">
          <a href="#" class="right-arrow" @click.prevent="switchView('team')">{{ t('communicationmessage_team') }}</a>
        </li>
        <li class="item">
          <a href="#" class="right-arrow" @click.prevent="switchView('instant')">{{ t('communicationmessage_instant_team') }}</a>
        </li>
        <li class="item">
          <a href="#" class="right-arrow" @click.prevent="switchView('solo')">{{ t('communicationmessage_solo') }}</a>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <button type="button" class="btn-base" :disabled="props.saving" @click="handleSave">
            {{ t('s_save') }}
          </button>
        </li>
      </ul>
    </div>
  </template>

  <!-- 详情编辑页（方向 / 战前 / 战后） -->
  <template v-else-if="view === 'detail'">
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('msg_title') }}</p>
        <div class="ds-fx fx-hz-c py-mc mx-auto">
          <p class="status-badge px-m mr-m fz-ss">{{ manualTab ? t('msg_tab_manual') : t('msg_tab_auto') }}</p>
          <p class="fz-s">{{ currentGroupTitle }}</p>
        </div>
      </h3>

      <ul class="system_set_box">
        <li class="item pa-m">
          <div class="ds-fx fx-hz-c py-mc mx-auto">
            <p v-if="detailKind === 'directions'" class="status-badge px-m mr-m fz-ss">{{ setLabel }}</p>
            <p class="status-badge px-m mr-m fz-ss">{{ detailKindLabel }}</p>
          </div>
        </li>

        <template v-if="detailKind === 'directions'">
          <li class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w5 fz-ll fw-b ta-c col-sub">N</div>
              <p class="w95 pa-s prompt-area ml-m">{{ t('msg_durability') }}</p>
            </div>
            <p class="pt-s col-danger fz-s">{{ t('msg_note_neutral') }}</p>
          </li>

          <li v-for="dir in directions" :key="dir.key" class="item pa-m ds-fx fx-va-c">
            <div class="w10"><span class="drc-arrow" :class="dir.css"></span></div>
            <div class="w90">
              <div
                class="stamp-inline"
                :class="{ 'has-stamp': dir.msg.uniqueMessageId > 1, focused: focusedDir === dir.key }"
                @click="focusDirection(dir.key)"
              >
                <img
                  v-if="dir.msg.uniqueMessageId > 1"
                  class="stamp-inline-img"
                  :src="`/images/customize/stamps/${dir.msg.uniqueMessageId}.webp`"
                  alt=""
                />
                <input
                  class="stamp-inline-input"
                  type="text"
                  maxlength="40"
                  readonly
                  :value="dir.msg.uniqueMessageId > 1 ? '' : dir.msg.messageText"
                  @focus="focusDirection(dir.key)"
                />
              </div>
            </div>
          </li>
        </template>

        <li v-else class="item pa-m">
          <div class="py-m ds-fx fx-va-c">
            <div class="stamp-inline w100" :class="{ 'has-stamp': activeMessage.uniqueMessageId > 1 }">
              <img
                v-if="activeMessage.uniqueMessageId > 1"
                class="stamp-inline-img"
                :src="`/images/customize/stamps/${activeMessage.uniqueMessageId}.webp`"
                alt=""
              />
              <input
                class="stamp-inline-input"
                type="text"
                maxlength="40"
                readonly
                :value="activeMessage.uniqueMessageId > 1 ? '' : activeMessage.messageText"
              />
            </div>
          </div>
        </li>
      </ul>

      <ul>
        <li class="item pa-m">
          <button type="button" class="btn-base" :disabled="props.saving" @click="decideDetail">{{ t('s_save') }}</button>
        </li>
        <li class="item pa-m ds-fx">
          <div class="w50 pr-s">
            <button type="button" class="btn-base" @click="revertDetail">{{ t('msg_revert') }}</button>
          </div>
          <div class="w50 pl-s">
            <button type="button" class="btn-base" @click="resetDetail">{{ t('msg_reset') }}</button>
          </div>
        </li>
      </ul>
    </div>

    <div class="tab_wrap mb-m">
      <div class="w95 mx-auto segment-box fz-ss">
        <label class="tab_label" :class="{ active: detailTab === 0 }" @click="detailTab = 0"><span class="label">{{ t('msg_template') }}</span></label>
        <label class="tab_label" :class="{ active: detailTab === 1 }" @click="detailTab = 1"><span class="label">{{ t('msg_direct_input') }}</span></label>
        <label class="tab_label" :class="{ active: detailTab === 2 }" @click="detailTab = 2"><span class="label">{{ t('msg_stamp') }}</span></label>
      </div>
    </div>

    <div v-if="detailTab === 0" class="box">
      <ul class="system_set_box">
        <li v-for="tpl in selectableTemplates" :key="tpl" class="item">
          <a href="#" class="right-arrow" @click.prevent="applyTemplate(tpl)">
            <p class="pa-s">{{ tpl }}</p>
          </a>
        </li>
      </ul>
    </div>

    <div v-else-if="detailTab === 1" class="box">
      <ul class="system_set_box">
        <li class="item pa-m">
          <input v-model="directText" class="input-txt" type="text" maxlength="40" />
          <div class="py-s">
            <button type="button" class="btn-base" @click="applyDirectText">{{ t('msg_change') }}</button>
          </div>
        </li>
      </ul>
    </div>

    <div v-else class="box">
      <ul class="system_set_box">
        <li class="item pa-m">
          <input v-model="stampFilter" class="input-txt" type="text" :placeholder="t('msg_filter')" @input="stampPage = 1" />
        </li>
        <li
          v-for="stamp in pagedStamps"
          :key="stamp.id"
          class="item pa-m stamp-list"
          :class="{ selected: activeMessage.uniqueMessageId === stamp.id }"
        >
          <div class="ds-fx fx-va-c">
            <p class="w100 fz-s pa-ss prompt-area"><span class="message-text">{{ stamp.value }}</span></p>
          </div>
          <div class="ds-fx fx-va-c">
            <div class="w85 normal-title-img">
              <img :src="`/images/customize/stamps/${stamp.id}.webp`" alt="" loading="lazy" />
            </div>
            <div class="w15 fx-item-c mt-m">
              <a href="#" class="btn-base select-message my-s" @click.prevent="applyStamp(stamp.id)">{{ t('msg_pick') }}</a>
            </div>
          </div>
        </li>
      </ul>
      <SnowPager v-model:page="stampPage" :page-count="stampPageCount" />
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="switchView(modeView)">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <!-- 模式总览页（自动 / 手动，完全对齐原 Blazor 贴纸与文本二选一展示） -->
  <template v-else>
    <div class="tab_wrap mb-m">
      <div class="w95 mx-auto segment-box fz-ss">
        <label class="tab_label" :class="{ active: !manualTab }" @click="manualTab = false"><span class="label">{{ t('msg_tab_auto') }}</span></label>
        <label class="tab_label" :class="{ active: manualTab }" @click="manualTab = true"><span class="label">{{ t('msg_tab_manual') }}</span></label>
      </div>
    </div>

    <!-- 自动页签 -->
    <div v-if="!manualTab" class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('msg_title') }}</p>
        <div class="ds-fx fx-hz-c py-mc mx-auto">
          <p class="status-badge px-m mr-m fz-ss">{{ t('msg_tab_auto') }}</p>
          <p class="fz-s">{{ currentGroupTitle }}</p>
        </div>
      </h3>
      <ul class="system_set_box">
        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('communicationmessage_prebattle') }}</h4>
          <div class="py-m ds-fx fx-va-c">
            <div class="w90 stamp-inline" :class="{ 'has-stamp': currentGroup.startMessage.uniqueMessageId > 1 }">
              <img
                v-if="currentGroup.startMessage.uniqueMessageId > 1"
                class="stamp-inline-img"
                :src="`/images/customize/stamps/${currentGroup.startMessage.uniqueMessageId}.webp`"
                alt=""
              />
              <span v-else class="stamp-inline-text">{{ textOrDash(currentGroup.startMessage.messageText) }}</span>
            </div>
            <div class="w25 pl-m">
              <button type="button" class="btn-base" @click="openDetail('start')">{{ t('msg_change') }}</button>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('communicationmessage_inbattle') }}</h4>
          <div class="py-m ds-fx fx-va-c">
            <div class="w100 stamp-inline">
              <span class="stamp-inline-text">{{ t('msg_durability') }}</span>
            </div>
          </div>
          <p class="fz-s col-danger">{{ t('msg_note_auto_battle') }}</p>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('communicationmessage_postbattle') }}</h4>
          <div class="py-m ds-fx fx-va-c">
            <div class="w90 stamp-inline" :class="{ 'has-stamp': currentGroup.endMessage.uniqueMessageId > 1 }">
              <img
                v-if="currentGroup.endMessage.uniqueMessageId > 1"
                class="stamp-inline-img"
                :src="`/images/customize/stamps/${currentGroup.endMessage.uniqueMessageId}.webp`"
                alt=""
              />
              <span v-else class="stamp-inline-text">{{ textOrDash(currentGroup.endMessage.messageText) }}</span>
            </div>
            <div class="w25 pl-m">
              <button type="button" class="btn-base" @click="openDetail('end')">{{ t('msg_change') }}</button>
            </div>
          </div>
          <p class="fz-s col-danger">{{ t('msg_note_defeat') }}</p>
        </li>
      </ul>
    </div>

    <!-- 手动页签 -->
    <template v-else>
      <div class="box">
        <h3>
          <p class="col-stand fw-b">{{ t('msg_title') }}</p>
          <div class="ds-fx fx-hz-c py-mc mx-auto">
            <p class="status-badge px-m mr-m fz-ss">{{ t('msg_tab_manual') }}</p>
            <p class="fz-s">{{ currentGroupTitle }}</p>
          </div>
        </h3>
        <ul class="system_set_box">
          <li class="item pa-m">
            <h4 class="ds-b w50 mx-auto sub-caption mb-l">{{ t('communicationmessage_prebattle') }}</h4>
          </li>
          <li class="item pa-m">
            <div class="w90 mx-auto stamp-inline" :class="{ 'has-stamp': currentGroup.startMessage.uniqueMessageId > 1 }">
              <img
                v-if="currentGroup.startMessage.uniqueMessageId > 1"
                class="stamp-inline-img"
                :src="`/images/customize/stamps/${currentGroup.startMessage.uniqueMessageId}.webp`"
                alt=""
              />
              <span v-else class="stamp-inline-text">{{ textOrDash(currentGroup.startMessage.messageText) }}</span>
            </div>
            <p class="pt-s col-danger fz-s">{{ t('msg_note_manual_start') }}</p>
          </li>
        </ul>
      </div>

      <div class="box">
        <ul class="system_set_box">
          <li class="item pa-m">
            <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('communicationmessage_inbattle') }}</h4>
            <div class="ds-fx fx-va-c fx-hz-c">
              <div class="w55 select-box mx-ss">
                <select v-model.number="setIndex">
                  <option v-for="idx in [0, 1, 2]" :key="idx" :value="idx">{{ t('msg_set_label') }} {{ idx + 1 }}</option>
                </select>
              </div>
              <div class="w45">
                <button type="button" class="btn-base" @click="applyActiveSet">{{ t('msg_set_apply') }}</button>
              </div>
            </div>
          </li>

          <li class="item pa-m">
            <div class="ds-fx fx-va-c">
              <div class="w5 fz-ll fw-b ta-c col-sub">N</div>
              <p class="w95 pa-s prompt-area ml-m">{{ t('msg_durability') }}</p>
            </div>
            <p class="pt-s col-danger fz-s">{{ t('msg_note_neutral') }}</p>
          </li>

          <li v-for="dir in directions" :key="dir.key" class="item pa-m ds-fx fx-va-c">
            <div class="w10"><span class="drc-arrow" :class="dir.css"></span></div>
            <div class="w90 stamp-inline" :class="{ 'has-stamp': dir.msg.uniqueMessageId > 1 }">
              <img
                v-if="dir.msg.uniqueMessageId > 1"
                class="stamp-inline-img"
                :src="`/images/customize/stamps/${dir.msg.uniqueMessageId}.webp`"
                alt=""
              />
              <span v-else class="stamp-inline-text">{{ textOrDash(dir.msg.messageText) }}</span>
            </div>
            <div class="w25 pl-m">
              <button type="button" class="btn-base" @click="openDetail('directions', dir.key)">{{ t('msg_change') }}</button>
            </div>
          </li>
        </ul>
      </div>
    </template>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <button type="button" class="btn-base" :disabled="props.saving" @click="handleSave">{{ t('s_save') }}</button>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="switchView('top')">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>
</template>
