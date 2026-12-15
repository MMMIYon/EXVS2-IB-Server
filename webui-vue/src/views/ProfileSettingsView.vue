<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute } from 'vue-router'
import { portalApi } from '@/api/portal'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'

const { t } = useI18n()
const route = useRoute()
const auth = useAuthStore()
const toast = useToastStore()

const chipId = computed(() => String(route.params.chipId || ''))
const loading = ref(true)
const saving = ref(false)

const recordDisplayMode = ref(0)
const openPlayerLevel = ref(0)
const openTeamInfo = ref(1)
const openFriendInfo = ref(1)
const openQq = ref(0)
const contactQq = ref('')

onMounted(async () => {
  const code = auth.accessCode.trim()
  const chip = chipId.value.trim()
  if (!code || !chip) {
    loading.value = false
    return
  }

  try {
    const res = await portalApi.getPrivacy(code, chip)
    if (res?.data) {
      recordDisplayMode.value = res.data.recordDisplayMode ?? 0
      openPlayerLevel.value = res.data.openEchelon ? 1 : 0
      openTeamInfo.value = res.data.openGroupInfo ? 1 : 0
      openFriendInfo.value = res.data.openFriendInfo ? 1 : 0
      openQq.value = res.data.openEmailInfo ? 1 : 0
      contactQq.value = res.data.contactQq ?? ''
    }
  } catch {
    // 忽略读取错误，按默认值显示
  } finally {
    loading.value = false
  }
})

async function handleSave() {
  if (saving.value) return
  saving.value = true
  try {
    await portalApi.savePrivacy({
      accessCode: auth.accessCode.trim(),
      chipId: chipId.value.trim(),
      recordDisplayMode: Number(recordDisplayMode.value),
      openRecord: Number(recordDisplayMode.value) !== 3,
      openEchelon: Number(openPlayerLevel.value) === 1,
      openGroupInfo: Number(openTeamInfo.value) === 1,
      openFriendInfo: Number(openFriendInfo.value) === 1,
      openEmailInfo: Number(openQq.value) === 1,
      contactQq: contactQq.value,
    })
    const backTo = `/Cards/Profile/${encodeURIComponent(chipId.value)}`
    toast.success(`${t('profile_setting')}保存成功`, { backTo })
  } catch (e) {
    const backTo = `/Cards/Profile/${encodeURIComponent(chipId.value)}`
    toast.error(`${t('profile_setting')}保存失败：${e instanceof Error ? e.message : String(e)}`, { backTo })
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 profile"></span>{{ t('s_account') }}</p>
  </h2>

  <div v-if="loading" class="box">
    <h3>
      <p class="col-stand fw-b">{{ t('s_account') }}</p>
    </h3>
    <ul>
      <li class="item pa-m">Loading...</li>
    </ul>
  </div>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_record') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box">
            <select v-model.number="recordDisplayMode">
              <option class="select-option" :value="0">{{ t('profile_record_total') }}</option>
              <option class="select-option" :value="1">{{ t('profile_record_classmatch') }}</option>
              <option class="select-option" :value="2">{{ t('profile_record_shop') }}</option>
              <option class="select-option" :value="3">{{ t('profile_hide') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_level') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box">
            <select v-model.number="openPlayerLevel">
              <option class="select-option" :value="0">{{ t('profile_hide') }}</option>
              <option class="select-option" :value="1">{{ t('profile_show') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_team') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box">
            <select v-model.number="openTeamInfo">
              <option class="select-option" :value="0">{{ t('profile_hide') }}</option>
              <option class="select-option" :value="1">{{ t('profile_show') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_friend') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <div class="select-box">
            <select v-model.number="openFriendInfo">
              <option class="select-option" :value="0">{{ t('profile_hide') }}</option>
              <option class="select-option" :value="1">{{ t('profile_show') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_qq') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <input
            v-model="contactQq"
            type="text"
            class="input-txt mb-m"
            maxlength="12"
            :placeholder="t('profile_qq_placeholder')"
          />
          <div class="select-box">
            <select v-model.number="openQq">
              <option class="select-option" :value="0">{{ t('profile_hide') }}</option>
              <option class="select-option" :value="1">{{ t('profile_show') }}</option>
            </select>
          </div>
        </li>
      </ul>
    </div>

    <button type="button" class="btn-base mx-auto w90" :disabled="saving" @click="handleSave">
      {{ t('s_save') }}
    </button>

    <div class="box mt-l">
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/Profile/${encodeURIComponent(chipId)}`" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
