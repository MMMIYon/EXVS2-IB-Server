<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { http } from '@/api/http'
import { socialApi } from '@/api/social'
import type { PortalGroupAssetItem, PortalGroupAssetsView, PortalGroupView } from '@/api/types'
import GroupTagBanner from '@/components/GroupTagBanner.vue'
import SnowPager from '@/components/SnowPager.vue'
import { useAuthStore } from '@/stores/auth'
import { useToastStore } from '@/stores/toast'
import { pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

const ASSET_PAGE_SIZE = 20

const { t, locale } = useI18n()
const auth = useAuthStore()
const toast = useToastStore()

const loading = ref(true)
const tab = ref(0)
const assetPage = ref(1)
const group = ref<PortalGroupView | null>(null)
const assets = ref<PortalGroupAssetsView>({ bases: [], parts: [], effects: [] })
const message = ref<string | null>(null)

const name = ref('')
const description = ref('')
const emblemBase = ref(0)
const emblemParts = ref(0)
const emblemEffect = ref(0)
const recruiting = ref(true)

const isDirty = computed(() => {
  const g = group.value
  if (!g) return false
  return (
    name.value !== (g.name ?? '') ||
    description.value !== (g.description ?? '') ||
    emblemBase.value !== (g.emblemBaseId ?? 0) ||
    emblemParts.value !== (g.emblemPartsId ?? 0) ||
    emblemEffect.value !== (g.emblemEffectId ?? 0) ||
    recruiting.value !== !!g.recruiting
  )
})

const isEmblemEmpty = computed(
  () => emblemBase.value === 0 && emblemParts.value === 0 && emblemEffect.value === 0,
)

const currentAssetList = computed<PortalGroupAssetItem[]>(() => {
  if (tab.value === 1) return assets.value.bases ?? []
  if (tab.value === 2) return assets.value.parts ?? []
  if (tab.value === 3) return assets.value.effects ?? []
  return []
})

const currentAssetFolder = computed(() => {
  if (tab.value === 1) return 'background'
  if (tab.value === 2) return 'parts'
  if (tab.value === 3) return 'effect'
  return 'background'
})

const currentSelectedId = computed(() => {
  if (tab.value === 1) return emblemBase.value
  if (tab.value === 2) return emblemParts.value
  if (tab.value === 3) return emblemEffect.value
  return 0
})

const totalPages = computed(() => Math.max(1, Math.ceil(currentAssetList.value.length / ASSET_PAGE_SIZE)))

const safePage = computed(() => Math.min(Math.max(1, assetPage.value), totalPages.value))

const pageItems = computed(() => {
  const start = (safePage.value - 1) * ASSET_PAGE_SIZE
  return currentAssetList.value.slice(start, start + ASSET_PAGE_SIZE)
})

function selectTab(nextTab: number) {
  tab.value = nextTab
  assetPage.value = 1
}

function selectAsset(itemId: number) {
  if (tab.value === 1) emblemBase.value = itemId
  else if (tab.value === 2) emblemParts.value = itemId
  else if (tab.value === 3) emblemEffect.value = itemId
}

function undoChanges() {
  const g = group.value
  if (!g) return
  name.value = g.name ?? ''
  description.value = g.description ?? ''
  emblemBase.value = g.emblemBaseId ?? 0
  emblemParts.value = g.emblemPartsId ?? 0
  emblemEffect.value = g.emblemEffectId ?? 0
  recruiting.value = !!g.recruiting
}

async function resetEmblem() {
  emblemBase.value = 0
  emblemParts.value = 0
  emblemEffect.value = 0
  await save()
}

async function save() {
  if (!auth.accessCode || !auth.chipId) return
  try {
    const res = await socialApi.updateGroup({
      accessCode: auth.accessCode,
      chipId: auth.chipId,
      groupName: name.value,
      description: description.value,
      emblemBaseId: emblemBase.value,
      emblemPartsId: emblemParts.value,
      emblemEffectId: emblemEffect.value,
      plateId: 1,
      recruiting: recruiting.value,
    })

    if (res?.success) {
      toast.success(res.message || '保存成功')
      if (group.value) {
        group.value.name = name.value.trim()
        group.value.description = description.value.trim()
        group.value.emblemBaseId = emblemBase.value
        group.value.emblemPartsId = emblemParts.value
        group.value.emblemEffectId = emblemEffect.value
        group.value.recruiting = recruiting.value
      }
    } else {
      toast.warning(res?.message || '保存失败')
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : String(e))
  }
}

async function loadFallbackAssetList(file: string, maxId: number): Promise<PortalGroupAssetItem[]> {
  try {
    const raw = await http.get<LocalizedCatalogItem[]>(`/data/team/${file}`)
    const list: PortalGroupAssetItem[] = [{ id: 0, name: '无' }]
    for (const item of raw || []) {
      if (!item || typeof item.Id !== 'number' || item.Id <= 0 || item.Id > maxId) continue
      list.push({
        id: item.Id,
        name: pickLocalizedValue(item, locale.value) || `#${item.Id}`,
      })
    }
    return list
  } catch {
    return []
  }
}

onMounted(async () => {
  const ok = await auth.loadCurrentCard()
  if (!ok || !auth.accessCode || !auth.chipId) {
    loading.value = false
    return
  }

  try {
    const [assetsRes, groupRes] = await Promise.all([
      socialApi.getGroupAssets().catch(() => null),
      socialApi.getMyGroup(auth.accessCode, auth.chipId),
    ])
    const apiAssets = assetsRes?.data ?? { bases: [], parts: [], effects: [] }
    const [bases, parts, effects] = await Promise.all([
      (apiAssets.bases?.length ?? 0) > 1 ? Promise.resolve(apiAssets.bases) : loadFallbackAssetList('Backgrounds.json', 60),
      (apiAssets.parts?.length ?? 0) > 1 ? Promise.resolve(apiAssets.parts) : loadFallbackAssetList('Emblems.json', 115),
      (apiAssets.effects?.length ?? 0) > 1 ? Promise.resolve(apiAssets.effects) : loadFallbackAssetList('Effects.json', 24),
    ])
    assets.value = { bases, parts, effects }
    group.value = groupRes?.data ?? null
  } catch (e: unknown) {
    message.value = e instanceof Error ? e.message : String(e)
  }

  if (group.value) {
    undoChanges()
  }

  loading.value = false
})
</script>

<template>
  <h2><p class="header-title"><span class="category-icon friend"></span>{{ t('s_friend_group') }}</p></h2>

  <div v-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <div v-else-if="!group" class="box">
    <ul><li class="item pa-m">{{ message || t('team_not_joined') }}</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <h3><p class="col-stand fw-b">{{ t('group_customize_title') }}</p></h3>
      <ul>
        <li class="item pa-m">
          <GroupTagBanner
            :name="name"
            :total-group-tag-point="group.totalGroupTagPoint"
            :emblem-base-id="emblemBase"
            :emblem-parts-id="emblemParts"
            :emblem-effect-id="emblemEffect"
          />
        </li>
        <li class="item pa-m">
          <div class="ds-fx fx-va-c">
            <div class="w50 mr-ss">
              <button
                type="button"
                class="btn-base w100"
                :class="{ denial: !recruiting }"
                @click="recruiting = !recruiting"
              >
                公开招募：{{ recruiting ? 'ON' : 'OFF' }}
              </button>
            </div>
            <div class="w50 ml-ss">
              <button
                type="button"
                class="btn-base w100"
                :class="{ disabled: !isDirty }"
                :disabled="!isDirty"
                @click="save"
              >
                {{ t('s_save') }}
              </button>
            </div>
          </div>
        </li>
        <li class="item pa-m">
          <div class="ds-fx">
            <button
              type="button"
              class="btn-base mr-ss denial"
              :class="{ disabled: !isDirty }"
              :disabled="!isDirty"
              @click="undoChanges"
            >
              撤销
            </button>
            <button
              type="button"
              class="btn-base ml-ss denial"
              :class="{ disabled: isEmblemEmpty }"
              :disabled="isEmblemEmpty"
              @click="resetEmblem"
            >
              重置
            </button>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <div class="segment-box">
            <label class="tab_label" :class="{ active: tab === 0 }" @click="selectTab(0)"><span class="label">名称</span></label>
            <label class="tab_label" :class="{ active: tab === 1 }" @click="selectTab(1)"><span class="label">背景</span></label>
            <label class="tab_label" :class="{ active: tab === 2 }" @click="selectTab(2)"><span class="label">图标</span></label>
            <label class="tab_label" :class="{ active: tab === 3 }" @click="selectTab(3)"><span class="label">特效</span></label>
          </div>
        </li>

        <li v-if="tab === 0" class="item pa-m">
          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">团队名称</h4>
          <input
            v-model="name"
            type="text"
            class="input-txt mb-m"
            maxlength="12"
            :placeholder="t('group_name_placeholder')"
          />
          <p class="fz-s mb-l">{{ t('group_name_rule') }}</p>

          <h4 class="ds-b w50 mx-auto sub-caption fz-s mb-m">团队简介</h4>
          <input
            v-model="description"
            type="text"
            class="input-txt"
            maxlength="200"
            :placeholder="t('group_desc_placeholder')"
          />
        </li>

        <template v-else>
          <li v-for="asset in pageItems" :key="asset.id" class="item pa-m">
            <div class="ds-fx fx-va-c fx-hz-s">
              <img
                class="w20 lazy tag-emb"
                :src="asset.id > 0 ? `/images/group/${currentAssetFolder}/${asset.id}.webp` : '/images/mode/route/0.webp'"
                :alt="asset.name"
              />
              <p class="w65 fz-s mx-ss">{{ asset.name }}</p>
              <button
                type="button"
                class="btn-base w15"
                :class="{ disabled: currentSelectedId === asset.id }"
                :disabled="currentSelectedId === asset.id"
                @click="selectAsset(asset.id)"
              >
                选择
              </button>
            </div>
          </li>

          <li v-if="totalPages > 1" class="item pt-m pb-s">
            <SnowPager :page="safePage" :page-count="totalPages" @update:page="assetPage = $event" />
          </li>
        </template>
      </ul>
    </div>
  </template>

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
