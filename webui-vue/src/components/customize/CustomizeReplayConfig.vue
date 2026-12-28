<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { customizeApi, type ReplayConfigDto } from '@/api/customize'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const props = defineProps<{
  chipId: string
}>()

const { t } = useI18n()
const auth = useAuthStore()
const toast = useToastStore()

const saving = ref(false)
const form = ref<ReplayConfigDto>({
  view1: 0,
  view2Player: 0,
  view2Team: 0,
  useCustomizeBgmFlag: 0,
  timeline: 1,
  hideName: 0,
})

onMounted(async () => {
  if (!auth.accessCode || !props.chipId) return
  try {
    const res = await customizeApi.getReplayConfig(auth.accessCode, props.chipId)
    if (res?.data) {
      form.value = { ...form.value, ...res.data }
    }
  } catch (e) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
})

async function handleSave() {
  if (saving.value) return
  saving.value = true
  try {
    const res = await customizeApi.saveReplayConfig(auth.accessCode, props.chipId, form.value)
    const backTo = `/Cards/Customize/${encodeURIComponent(props.chipId)}/basic`
    if (res?.success) {
      toast.success(`${t('s_replay_config')}保存成功`, { backTo })
    } else {
      toast.error(`${t('s_replay_config')}保存失败`, { backTo })
    }
  } catch (e) {
    const backTo = `/Cards/Customize/${encodeURIComponent(props.chipId)}/basic`
    toast.error(`${t('s_replay_config')}保存失败：${e instanceof Error ? e.message : String(e)}`, { backTo })
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('replay_config_title') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_view1') }}</h4>
        <div class="select-box">
          <select v-model.number="form.view1">
            <option :value="0">{{ t('replay_view_player') }}</option>
            <option :value="1">{{ t('replay_view_team') }}</option>
            <option :value="2">{{ t('replay_view_dynamic') }}</option>
            <option :value="3">{{ t('replay_view_play') }}</option>
          </select>
        </div>
      </li>

      <li v-if="form.view1 === 0 || form.view1 === 2" class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_view2') }}</h4>
        <div class="select-box">
          <select v-model.number="form.view2Player">
            <option :value="0">{{ t('replay_view2_a1') }}</option>
            <option :value="1">{{ t('replay_view2_a2') }}</option>
            <option :value="2">{{ t('replay_view2_b1') }}</option>
            <option :value="3">{{ t('replay_view2_b2') }}</option>
          </select>
        </div>
      </li>

      <li v-else-if="form.view1 === 1" class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_view2_team') }}</h4>
        <div class="select-box">
          <select v-model.number="form.view2Team">
            <option :value="0">{{ t('replay_team_a') }}</option>
            <option :value="1">{{ t('replay_team_b') }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_timeline') }}</h4>
        <div class="select-box">
          <select v-model.number="form.timeline">
            <option :value="0">{{ t('replay_hide') }}</option>
            <option :value="1">{{ t('replay_show') }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_bgm') }}</h4>
        <div class="select-box">
          <select v-model.number="form.useCustomizeBgmFlag">
            <option :value="0">{{ t('replay_unused') }}</option>
            <option :value="1">{{ t('replay_used') }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <h4 class="ds-b w50 mx-auto mb-m sub-caption fz-s">{{ t('replay_config_hide_name') }}</h4>
        <div class="select-box">
          <select v-model.number="form.hideName">
            <option :value="0">{{ t('replay_do_not_hide') }}</option>
            <option :value="1">{{ t('replay_hide') }}</option>
          </select>
        </div>
      </li>

      <li class="item pa-m">
        <button type="button" class="btn-base w100" :disabled="saving" @click="handleSave">
          {{ t('s_save') }}
        </button>
      </li>
    </ul>
  </div>
</template>
