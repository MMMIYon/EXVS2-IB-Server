<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { socialApi } from '@/api/social'
import type { PortalGroupView } from '@/api/types'
import GroupTagBanner from '@/components/GroupTagBanner.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const router = useRouter()
const auth = useAuthStore()

const token = ref('')
const message = ref<string | null>(null)
const recruiting = ref<PortalGroupView[]>([])

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) return

  try {
    const res = await socialApi.listRecruitingGroups(auth.accessCode, auth.chipId, 1, 20)
    recruiting.value = res?.data?.items ?? []
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }
})

async function joinByToken() {
  if (!token.value.trim() || !auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.joinGroup(auth.accessCode, auth.chipId, { token: token.value.trim() })
    message.value = res?.message ?? null
    if (res?.success) {
      router.push('/Social/team')
    }
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }
}
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('group_join_title') }}</p></h2>

  <div v-if="message" class="box">
    <ul><li class="item pa-m">{{ message }}</li></ul>
  </div>

  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('group_join_by_code') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <div class="ds-fx">
          <div class="w70 mr-s">
            <input
              v-model="token"
              type="text"
              class="input-txt"
              maxlength="32"
              :placeholder="t('group_invite_placeholder')"
            />
          </div>
          <div class="w30">
            <button type="button" class="btn-base w100" @click="joinByToken">{{ t('group_join_button') }}</button>
          </div>
        </div>
      </li>
    </ul>
  </div>

  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('group_recruiting_title') }}</p></h3>
    <ul>
      <li v-if="recruiting.length === 0" class="item pa-m">
        <p class="fz-s">{{ t('group_recruiting_none') }}</p>
      </li>
      <li v-for="group in recruiting" :key="group.groupId" class="item">
        <RouterLink :to="`/Group/Detail/${group.groupId}`" class="right-arrow">
          <GroupTagBanner
            :name="group.name"
            :total-group-tag-point="group.totalGroupTagPoint"
            :emblem-base-id="group.emblemBaseId"
            :emblem-parts-id="group.emblemPartsId"
            :emblem-effect-id="group.emblemEffectId"
          />
          <p v-if="group.description && group.description.trim()" class="fz-xs col-sub mt-ss">
            {{ group.description }}
          </p>
        </RouterLink>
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
