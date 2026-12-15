<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { TrainingProfileDto } from '@/api/customize'
import BurstMark from '@/components/BurstMark.vue'
import OfficialMobileSuitList, { type AggregatedMobileSuit } from '@/components/OfficialMobileSuitList.vue'
import { pickLocalizedValue } from '@/utils/gameFormat'

const props = defineProps<{
  profile: TrainingProfileDto
  mobileSuits: AggregatedMobileSuit[]
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()

const CPU_LEVELS = [
  { id: 0, value: 'STOP' },
  { id: 1, value: 'EASY' },
  { id: 2, value: 'NORMAL' },
  { id: 3, value: 'HARD' },
  { id: 4, value: 'EXTREME' },
  { id: 5, value: 'WALK' },
  { id: 6, value: 'AVOID' },
  { id: 7, value: 'JUMP(LOW)' },
  { id: 8, value: 'JUMP(MIDDLE)' },
  { id: 9, value: 'JUMP(HIGH)' },
]

const EX_BURST_LEVELS = [
  { id: 0, value: '0%' },
  { id: 1, value: '100%' },
  { id: 2, value: '200%' },
  { id: 3, value: '200%(R)' },
  { id: 4, value: '200%(R) EX BURST X' },
]

const COMMAND_HINT_OPTIONS = [
  { id: 0, value: 'None' },
  { id: 1, value: 'Arcade Button' },
  { id: 2, value: 'Operation Name' },
]

const ARMOR_OPTIONS = [
  { id: 0, value: '100%' },
  { id: 1, value: '50%' },
  { id: 2, value: '33%' },
  { id: 3, value: '25%' },
  { id: 4, value: '20%' },
]

const BURST_OPTIONS = [
  { id: 0, name: 'Extend', css: 'ext' },
  { id: 1, name: 'Fighting', css: 'fig' },
  { id: 2, name: 'Shooting', css: 'sho' },
]

const selectingMs = ref(false)
const burstPickerOpen = ref(false)

const currentMsName = computed(() => {
  const item = props.mobileSuits.find((m) => m.Id === props.profile.mstMobileSuitId)
  return pickLocalizedValue(item, locale.value) || `MS ${props.profile.mstMobileSuitId}`
})

const currentBurstName = computed(() => {
  if (props.profile.burstType === 0) return 'Extend'
  if (props.profile.burstType === 1) return 'Fighting'
  if (props.profile.burstType === 2) return 'Shooting'
  return String(props.profile.burstType)
})

const cpuAutoGuard = computed({
  get: () => (props.profile.cpuAutoGuard ? '1' : '0'),
  set: (v: string) => {
    props.profile.cpuAutoGuard = v === '1'
  },
})

const cpuAutoHeal = computed({
  get: () => (props.profile.cpuAutoHeal ? '1' : '0'),
  set: (v: string) => {
    props.profile.cpuAutoHeal = v === '1'
  },
})

const exOverLimit = computed({
  get: () => (props.profile.exOverLimit ? '1' : '0'),
  set: (v: string) => {
    props.profile.exOverLimit = v === '1'
  },
})

const damageDisplay = computed({
  get: () => (props.profile.damageDisplay ? '1' : '0'),
  set: (v: string) => {
    props.profile.damageDisplay = v === '1'
  },
})

const fastReload = computed({
  get: () => (props.profile.fastReload ? '1' : '0'),
  set: (v: string) => {
    props.profile.fastReload = v === '1'
  },
})

function openMsPicker() {
  selectingMs.value = true
  emit('subViewChanged', true)
}

function closeMsPicker() {
  selectingMs.value = false
  emit('subViewChanged', false)
}

function onMsSelected(msId: number) {
  props.profile.mstMobileSuitId = msId
  closeMsPicker()
}

function resetDefaults() {
  props.profile.cpuLevel = 0
  props.profile.exBurstGauge = 0
  props.profile.cpuAutoGuard = true
  props.profile.cpuAutoHeal = false
  props.profile.exOverLimit = false
  props.profile.armor = 0
  props.profile.damageDisplay = true
  props.profile.commandGuideDisplay = 0
  props.profile.fastReload = false
}
</script>

<template>
  <template v-if="selectingMs">
    <OfficialMobileSuitList
      :mobile-suits="props.mobileSuits"
      :selected-ms-id="props.profile.mstMobileSuitId"
      @select="onMsSelected"
    />
    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="closeMsPicker">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <div v-else class="box">
    <h3><p class="col-stand fw-b">{{ t('training_profile') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_ms') }}</h4>
        <div class="ds-fx fx-va-c">
          <div class="w20">
            <img :src="`/images/ms/icon/${props.profile.mstMobileSuitId}_0.webp`" class="item-icon-img" alt="" />
          </div>
          <div class="w65 prompt-area mx-ss">
            <p class="fz-s">{{ currentMsName }}</p>
          </div>
          <div class="w15">
            <a href="#" class="btn-base" @click.prevent="openMsPicker">{{ t('msg_change') }}</a>
          </div>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('training_profile_bursttype') }}</h4>
        <div class="ds-fx fx-va-c">
          <div class="w85 mr-s burst-line" style="display: flex; align-items: center; justify-content: flex-start; gap: 8px">
            <BurstMark :burst-type="props.profile.burstType" extra-class="mr-ss" />
            <span class="fz-m fw-b">{{ currentBurstName }}</span>
          </div>
          <div class="w15">
            <a href="#" class="btn-base" @click.prevent="burstPickerOpen = !burstPickerOpen">{{ t('msg_change') }}</a>
          </div>
        </div>
        <div v-if="burstPickerOpen" class="ds-fx fx-hz-c mt-m">
          <a
            v-for="b in BURST_OPTIONS"
            :key="b.id"
            class="burst-pick mx-s"
            :class="{ active: props.profile.burstType === b.id }"
            href="#"
            @click.prevent="props.profile.burstType = b.id; burstPickerOpen = false"
          >
            <span class="burst-img va-m" :class="b.css"></span>
            <span class="fz-s">{{ b.name }}</span>
          </a>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_cpu_levels') }}</h4>
        <div class="select-box">
          <select v-model.number="props.profile.cpuLevel">
            <option v-for="item in CPU_LEVELS" :key="item.id" class="select-option" :value="item.id">{{ item.value }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_cpu_auto_guard') }}</h4>
        <div class="select-box">
          <select v-model="cpuAutoGuard">
            <option class="select-option" value="0">OFF</option>
            <option class="select-option" value="1">ON</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_cpu_auto_heal') }}</h4>
        <div class="select-box">
          <select v-model="cpuAutoHeal">
            <option class="select-option" value="0">OFF</option>
            <option class="select-option" value="1">ON</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_ex_burst_levels') }}</h4>
        <div class="select-box">
          <select v-model.number="props.profile.exBurstGauge">
            <option v-for="item in EX_BURST_LEVELS" :key="item.id" class="select-option" :value="item.id">{{ item.value }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">EX OVER LIMIT</h4>
        <div class="select-box">
          <select v-model="exOverLimit">
            <option class="select-option" value="0">OFF</option>
            <option class="select-option" value="1">ON</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_armor') }}</h4>
        <div class="select-box">
          <select v-model.number="props.profile.armor">
            <option v-for="item in ARMOR_OPTIONS" :key="item.id" class="select-option" :value="item.id">{{ item.value }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_damage_display') }}</h4>
        <div class="select-box">
          <select v-model="damageDisplay">
            <option class="select-option" value="0">OFF</option>
            <option class="select-option" value="1">ON</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_command_hint') }}</h4>
        <div class="select-box">
          <select v-model.number="props.profile.commandGuideDisplay">
            <option v-for="item in COMMAND_HINT_OPTIONS" :key="item.id" class="select-option" :value="item.id">{{ item.value }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('training_profile_fast_reload') }}</h4>
        <div class="select-box">
          <select v-model="fastReload">
            <option class="select-option" value="0">OFF</option>
            <option class="select-option" value="1">ON</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <div class="ds-fx fx-va-c pa-m">
          <a href="#" class="btn-base mr-s" @click.prevent="emit('save')">{{ t('s_save') }}</a>
          <a href="#" class="btn-base denial" @click.prevent="resetDefaults">{{ t('msg_reset') }}</a>
        </div>
      </li>
    </ul>
  </div>
</template>
