<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull } from '@/api/customize'
import { useToastStore } from '@/stores/toast'

const props = defineProps<{
  chipId: string
  profile: BasicProfileFull
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t } = useI18n()
const toast = useToastStore()

async function copyPlayerId() {
  try {
    await navigator.clipboard.writeText(props.chipId)
    toast.success(t('profile_id_copied'))
  } catch {
    toast.info(props.chipId)
  }
}
</script>

<template>
  <div class="box">
    <h3 class="col-stand fw-b">{{ t('playername_title') }}</h3>
    <ul>
      <li class="item pa-m">
        <p class="status-badge fz-xs">{{ t('playername_current') }}</p>
        <div class="prompt-area my-m">
          <p class="pa-s fz-l">{{ props.profile.userName }}</p>
        </div>
      </li>
      <li class="item pa-m">
        <p class="status-badge fz-xs">{{ t('player_id') }}</p>
        <div class="prompt-area my-m">
          <p class="pa-s fz-l">{{ props.chipId }}</p>
        </div>
      </li>
      <li class="item pa-m">
        <a href="#" class="mx-auto btn-base clipboard-btn" @click.prevent="copyPlayerId">
          {{ t('player_id_copy') }}
        </a>
      </li>
    </ul>
  </div>

  <div class="box">
    <h3 class="col-stand fw-b">{{ t('playername_apply') }}</h3>
    <ul>
      <li class="item pa-m">
        <p class="fz-s mb-l">{{ t('playername_apply_hint') }}</p>
        <input
          v-model="props.profile.userName"
          type="text"
          name="player_name"
          class="input-txt"
          maxlength="12"
          :placeholder="t('playername_placeholder')"
        />
        <p class="pt-l pb-l fz-s mt-s">{{ t('playername_rule') }}</p>
        <div class="py-s">
          <button type="button" class="btn-base" :disabled="props.saving" @click="emit('save')">
            {{ t('playername_submit') }}
          </button>
        </div>
      </li>
    </ul>
  </div>
</template>
