<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { customizeApi } from '@/api/customize'
import OfficialMobileSuitList, { type AggregatedMobileSuit } from '@/components/OfficialMobileSuitList.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'
import { pickLocalizedValue } from '@/utils/gameFormat'

const props = defineProps<{
  chipId: string
  mobileSuits: AggregatedMobileSuit[]
}>()

const emit = defineEmits<{
  subViewChanged: [hidden: boolean]
}>()

const { t, locale } = useI18n()
const auth = useAuthStore()
const toast = useToastStore()

const BURSTS = [
  { id: 0, css: 'ext', name: 'Extend' },
  { id: 1, css: 'fig', name: 'Fighting' },
  { id: 2, css: 'sho', name: 'Shooting' },
]

const OPTIONS = [
  { id: 1, point: 20, goodLuckEffect: true },
  { id: 2, point: 40, goodLuckEffect: true },
  { id: 3, point: 20, goodLuckEffect: true },
  { id: 4, point: 20, goodLuckEffect: true },
  { id: 5, point: 20, goodLuckEffect: true },
  { id: 6, point: 30, goodLuckEffect: false },
  { id: 7, point: 10, goodLuckEffect: false },
]

const GOOD_LUCK_ID = 6

const loading = ref(true)
const saving = ref(false)
const error = ref<string | null>(null)
const pickerOpen = ref(false)
const burstPickerOpen = ref(false)

const ownedPoints = ref(300)
const partnerMsId = ref(0)
const burstType = ref(0)
const useOptions = ref(true)
const slots = ref<[number, number, number]>([0, 0, 0])

const currentBurst = computed(() => BURSTS.find((b) => b.id === burstType.value) ?? BURSTS[0])

const partnerName = computed(() => {
  if (!partnerMsId.value) return '-'
  const ms = props.mobileSuits.find((m) => m.Id === partnerMsId.value)
  return pickLocalizedValue(ms, locale.value) || `MS ${partnerMsId.value}`
})

const consumedPoints = computed(() => {
  const unique = new Set(slots.value.filter((id) => id > 0))
  let total = 0
  for (const id of unique) {
    total += OPTIONS.find((o) => o.id === id)?.point ?? 0
  }
  return total
})

function isEquipped(optionId: number): boolean {
  return optionId > 0 && slots.value.includes(optionId)
}

const goodLuckValid = computed(() => {
  if (!isEquipped(GOOD_LUCK_ID)) return true
  return slots.value.some((id) => {
    if (id <= 0 || id === GOOD_LUCK_ID) return false
    return Boolean(OPTIONS.find((o) => o.id === id)?.goodLuckEffect)
  })
})

const canSave = computed(() => consumedPoints.value <= ownedPoints.value && goodLuckValid.value)

function optionName(id: number): string {
  return id === 0 ? '' : t(`route_battle_option_${id}_name`)
}

function openPicker() {
  pickerOpen.value = true
  burstPickerOpen.value = false
  emit('subViewChanged', true)
}

function closePicker() {
  pickerOpen.value = false
  emit('subViewChanged', false)
}

function selectPartner(msId: number) {
  partnerMsId.value = msId
  closePicker()
}

function toggleEquip(optionId: number) {
  if (optionId === 0) return
  const idx = slots.value.indexOf(optionId)
  if (idx >= 0) {
    slots.value[idx] = 0
    return
  }

  const opt = OPTIONS.find((o) => o.id === optionId)
  if (!opt || consumedPoints.value + opt.point > ownedPoints.value) return

  const emptyIdx = slots.value.indexOf(0)
  if (emptyIdx < 0) return

  useOptions.value = true
  slots.value[emptyIdx] = optionId
}

async function saveAll() {
  if (saving.value) return
  saving.value = true
  try {
    const res = await customizeApi.saveRouteBattle(auth.accessCode, props.chipId, {
      partnerMobileSuitId: partnerMsId.value,
      burstType: burstType.value,
      useOptions: useOptions.value,
      battleOption1: slots.value[0],
      battleOption2: slots.value[1],
      battleOption3: slots.value[2],
    })
    if (res?.success) {
      toast.success(`${t('s_route_battle')}保存成功`, { backTo: '/' })
    } else {
      toast.error(`${t('s_route_battle')}保存失败`, { backTo: '/' })
    }
  } catch (e) {
    toast.error(`${t('s_route_battle')}保存失败：${e instanceof Error ? e.message : String(e)}`, { backTo: '/' })
  } finally {
    saving.value = false
  }
}

onMounted(async () => {
  if (!auth.accessCode) {
    error.value = '请先登录卡片。'
    loading.value = false
    return
  }
  try {
    const res = await customizeApi.getRouteBattle(auth.accessCode, props.chipId)
    if (res?.data) {
      partnerMsId.value = res.data.partnerMobileSuitId ?? 0
      burstType.value = res.data.burstType ?? 0
      useOptions.value = res.data.useOptions ?? true
      slots.value = [res.data.battleOption1 ?? 0, res.data.battleOption2 ?? 0, res.data.battleOption3 ?? 0]
      ownedPoints.value = res.data.ownedPoints > 0 ? res.data.ownedPoints : 300
    }
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <template v-else-if="pickerOpen">
    <OfficialMobileSuitList
      :mobile-suits="props.mobileSuits"
      :selected-ms-id="partnerMsId"
      @select="selectPartner"
    />
    <div class="box">
      <ul>
        <li class="item">
          <a href="#" class="left-arrow" @click.prevent="closePicker">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </a>
        </li>
      </ul>
    </div>
  </template>

  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('route_battle_partner') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <div class="w20 mr-ss">
              <img :src="`/images/ms/icon/${partnerMsId}_0.webp`" class="lazy item-icon-img" style="display: inline" alt="" />
            </div>
            <div class="w65 mx-ss">
              <div class="prompt-area"><p class="fz-s">{{ partnerName }}</p></div>
            </div>
            <div class="w15">
              <a class="btn-base" href="#" @click.prevent="openPicker">{{ t('msg_change') }}</a>
            </div>
          </div>
        </li>

        <li class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-s">{{ t('route_battle_burst') }}</h4>
          <div class="ds-fx fx-va-c">
            <div class="w85 mr-s">
              <span class="burst-img va-m" :class="currentBurst.css"></span>
              <span class="fz-m fw-b">{{ currentBurst.name }}</span>
            </div>
            <div class="w15">
              <a class="btn-base" href="#" @click.prevent="burstPickerOpen = !burstPickerOpen">{{ t('msg_change') }}</a>
            </div>
          </div>

          <div v-if="burstPickerOpen" class="ds-fx fx-hz-c mt-m">
            <a
              v-for="burst in BURSTS"
              :key="burst.id"
              class="burst-pick mx-s"
              :class="{ active: burstType === burst.id }"
              href="#"
              @click.prevent="burstType = burst.id; burstPickerOpen = false"
            >
              <span class="burst-img va-m" :class="burst.css"></span>
              <span class="fz-s">{{ burst.name }}</span>
            </a>
          </div>
        </li>

        <li class="item pa-m">
          <div class="ds-fx mt-s mr-ss">
            <a class="btn-base" href="#" @click.prevent="saveAll">{{ t('s_save') }}</a>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('route_battle_options') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <div class="focus-item pa-ss my-s">
            <dl class="ds-fx fx-va-c">
              <dt class="w30 sub-caption fz-ss mr-ss">{{ t('route_battle_owned_points') }}</dt>
              <dd class="w70 ta-r fw-b">{{ ownedPoints }}<span class="col-sub fz-ss"> pt</span></dd>
            </dl>
          </div>
        </li>

        <li class="item pa-m">
          <div class="check-onoff py-xs">
            <label>
              <input v-model="useOptions" type="checkbox" />
              <span class="label"></span>
              <span class="label-txt fz-l mt-ss ml-s">{{ t('route_battle_use_options') }}</span>
            </label>
          </div>
        </li>

        <li class="item pa-m">
          <div class="prompt-area">
            <div class="ds-fx fx-va-c py-m">
              <div v-for="(slotOpt, idx) in slots" :key="idx" class="w30">
                <div class="mx-auto w50">
                  <a href="#" @click.prevent="toggleEquip(slotOpt)">
                    <img :src="`/images/mode/route/${slotOpt}.webp`" class="item-icon-img" alt="" />
                  </a>
                </div>
                <p class="ta-c fz-xs mt-m">{{ optionName(slotOpt) }}</p>
              </div>
            </div>
          </div>

          <div class="ds-fx fx-hz-e mt-l">
            <p class="ta-r w85 col-stand">{{ t('route_battle_total_points') }}</p>
            <p class="ta-r w15 col-light fw-b">{{ consumedPoints }}<span class="col-sub fz-ss fw-b"> pt</span></p>
          </div>

          <div class="my-l">
            <a
              href="#"
              class="btn-base"
              :class="{ disabled: !canSave || saving }"
              @click.prevent="canSave && saveAll()"
            >
              {{ t('s_save') }}
            </a>
          </div>

          <p class="col-danger fz-s">{{ t('route_battle_good_luck_note') }}</p>
          <p v-if="consumedPoints > ownedPoints" class="col-danger fz-s">{{ t('route_battle_points_not_enough') }}</p>
          <p v-if="!goodLuckValid" class="col-danger fz-s">{{ t('route_battle_good_luck_invalid') }}</p>
        </li>

        <li v-for="option in OPTIONS" :key="option.id" class="item pa-m">
          <div class="ds-fx fx-va-s fx-hz-s">
            <div class="w20">
              <img :src="`/images/mode/route/${option.id}.webp`" class="item-icon-img" alt="" />
            </div>
            <div class="w80 ml-ss">
              <div class="ds-fx fx-va-c mb-ss">
                <div class="w70 mx-ss">
                  <p class="prompt-area pa-ss mb-s">{{ optionName(option.id) }}</p>
                  <p class="ta-r fw-b">{{ option.point }}<span class="col-sub fz-ss"> pt</span></p>
                </div>
                <a href="#" class="btn-base w25" @click.prevent="toggleEquip(option.id)">
                  {{ isEquipped(option.id) ? t('route_battle_unequip') : t('route_battle_equip') }}
                </a>
              </div>
              <p class="col-stand fz-s">{{ t(`route_battle_option_${option.id}_desc`) }}</p>
            </div>
          </div>
        </li>
      </ul>
    </div>
  </template>
</template>
