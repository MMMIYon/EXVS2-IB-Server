<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()

const name = ref('')
const description = ref('')
const recruiting = ref(true)
const message = ref<string | null>(null)

const canCreate = computed(() => name.value.trim().length > 0)

onMounted(async () => {
  await auth.loadCurrentCard()
})

async function createGroup() {
  if (!canCreate.value || !auth.accessCode || !auth.chipId) return
  message.value = null

  try {
    const res = await socialApi.createGroup({
      accessCode: auth.accessCode,
      chipId: auth.chipId,
      groupName: name.value,
      description: description.value,
      emblemBaseId: 0,
      emblemPartsId: 0,
      emblemEffectId: 0,
      plateId: 1,
      recruiting: recruiting.value,
    })

    if (res?.success) {
      router.push('/Social/team')
    } else {
      message.value = res?.message ?? null
    }
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('group_create_title') }}</p></h2>

  <div v-if="message" class="box">
    <ul><li class="item pa-m">{{ message }}</li></ul>
  </div>

  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('group_create_title') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <p class="fz-s mb-m">{{ t('group_name_rule') }}</p>
        <input
          v-model="name"
          type="text"
          class="input-txt mb-m"
          maxlength="12"
          :placeholder="t('group_name_placeholder')"
        />
        <input
          v-model="description"
          type="text"
          class="input-txt mb-m"
          maxlength="200"
          :placeholder="t('group_desc_placeholder')"
        />
        <div class="mb-l">
          <label class="snow-switch">
            <input v-model="recruiting" type="checkbox" />
            <span class="snow-switch-slider"></span>
            <span class="fz-s">公开招募：{{ recruiting ? 'ON（对外可见）' : 'OFF（仅限邀请码）' }}</span>
          </label>
        </div>
        <button
          type="button"
          class="btn-base w100"
          :class="{ disabled: !canCreate }"
          :disabled="!canCreate"
          @click="createGroup"
        >
          {{ t('group_create_button') }}
        </button>
      </li>
    </ul>
  </div>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Social/team" class="left-arrow">
          <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
        </RouterLink>
      </li>
    </ul>
  </div>
</template>
