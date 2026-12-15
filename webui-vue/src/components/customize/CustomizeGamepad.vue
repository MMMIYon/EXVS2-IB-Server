<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { GamepadConfigDto } from '@/api/customize'
import { useCatalogStore } from '@/stores/catalog'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

const props = defineProps<{
  config: GamepadConfigDto
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t, locale } = useI18n()
const catalog = useCatalogStore()
const options = ref<LocalizedCatalogItem[]>([])

const KEY_SLOTS: Array<{ field: keyof GamepadConfigDto; css: string; label: string }> = [
  { field: 'ltKey', css: 'lt', label: 'LT' },
  { field: 'rtKey', css: 'rt', label: 'RT' },
  { field: 'lbKey', css: 'lb', label: 'LB' },
  { field: 'rbKey', css: 'rb', label: 'RB' },
  { field: 'yKey', css: 'cy', label: 'Y' },
  { field: 'xKey', css: 'cx', label: 'X' },
  { field: 'bKey', css: 'cb', label: 'B' },
  { field: 'aKey', css: 'ca', label: 'A' },
  { field: 'lsbKey', css: 'lsb', label: 'LSB' },
  { field: 'rsbKey', css: 'rsb', label: 'RSB' },
]

onMounted(async () => {
  const list = (await catalog.load<LocalizedCatalogItem[]>('gamepadOptions').catch(() => [])) || []
  options.value = [...list].sort((a, b) => a.Id - b.Id)
})
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('gamepadconfig') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="select-box w100">
          <select v-model.number="props.config.gamePadStyle">
            <option :value="0">{{ t('s_gamepad_unused') }}</option>
            <option :value="1">{{ t('s_gamepad_light') }}</option>
            <option :value="2">{{ t('s_gamepad_normal') }}</option>
            <option :value="3">{{ t('s_gamepad_custom') }}</option>
          </select>
        </div>
        <div class="col-danger pa-s my-s fz-ss">
          <p>{{ t('s_gamepad_hint') }}</p>
        </div>
      </li>

      <li class="item pa-m">
        <span class="official-label">{{ t('gamepad_command_display') }}</span>
        <div class="select-box w100">
          <select v-model.number="props.config.commandDispConfig">
            <option :value="0">None</option>
            <option :value="1">Arcade Button</option>
            <option :value="2">Operation Name</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <button type="button" class="btn-base" :disabled="props.saving" @click="emit('save')">
          {{ t('s_save') }}
        </button>
      </li>
    </ul>
  </div>

  <div v-if="props.config.gamePadStyle === 3" class="box">
    <h3><p class="col-stand fw-b">{{ t('s_keyconfig') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="keyconf-layout prompt-area">
          <img src="/images/ui/gamepad/gamepad-top.png" class="controller-side-img" alt="" />
          <img src="/images/ui/gamepad/gamepad-front.png" class="controller-front-img" alt="" />

          <div v-for="slot in KEY_SLOTS" :key="`m-${slot.css}`" class="keyconf-mark" :class="slot.css"></div>
          <div v-for="slot in KEY_SLOTS" :key="`t-${slot.css}`" class="keyconf-text fz-l fw-b" :class="slot.css">
            {{ slot.label }}
          </div>

          <div v-for="slot in KEY_SLOTS" :key="`k-${slot.css}`" class="keyconf" :class="slot.css">
            <div class="select-box sp">
              <select v-model.number="props.config[slot.field]">
                <option v-for="opt in options" :key="opt.Id" :value="opt.Id">
                  {{ pickLocalizedValue(opt, locale) }}
                </option>
              </select>
            </div>
          </div>
        </div>
      </li>
    </ul>
  </div>
</template>
