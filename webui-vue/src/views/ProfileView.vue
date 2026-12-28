<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { cardApi } from '@/api/card'
import { portalApi } from '@/api/portal'
import type {
  BasicProfile,
  CardBattleSummary,
  FavouriteMs,
  PlayerLevelProfile,
  PortalGroupView,
  PrivacyView,
} from '@/api/types'
import { useAuthStore } from '@/stores/auth'
import { useCatalogStore } from '@/stores/catalog'
import { useToastStore } from '@/stores/toast'
import { downloadFile } from '@/utils/download'
import {
  classImage,
  formatRate,
  getMasteryClass,
  groupPointLevel,
  pickLocalizedValue,
  type LocalizedCatalogItem,
} from '@/utils/gameFormat'

const { t, locale } = useI18n()
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const catalog = useCatalogStore()
const toast = useToastStore()

const chipId = computed(() => String(route.params.chipId || ''))
const loading = ref(true)
const exportEnabled = ref(false)
const deleteStep = ref<0 | 1 | 2>(0)
const deleting = ref(false)
const profile = ref<BasicProfile>({})
const playerLevel = ref<PlayerLevelProfile>({ playerLevel: 1, badgeId: 0 })
const summary = ref<CardBattleSummary | null>(null)
const favourites = ref<FavouriteMs[]>([])
const group = ref<PortalGroupView | null>(null)
const privacy = ref<PrivacyView | null>(null)
const mobileSuits = ref<LocalizedCatalogItem[]>([])

const showPlayerLevel = computed(() => privacy.value?.openEchelon ?? true)
const showTeamInfo = computed(() => privacy.value?.openGroupInfo ?? true)
const showFriendInfo = computed(() => privacy.value?.openFriendInfo ?? true)
const showQqInfo = computed(() => Boolean(privacy.value?.openEmailInfo && privacy.value?.contactQq?.trim()))
const showBattleRecord = computed(() => (privacy.value?.recordDisplayMode ?? 0) !== 3)

const displayBattleCount = computed(() => {
  const mode = privacy.value?.recordDisplayMode ?? 0
  if (mode === 1) {
    return (summary.value?.classMatchSolo?.battleCount ?? 0) + (summary.value?.classMatchTeam?.battleCount ?? 0)
  }
  if (mode === 2) {
    return (summary.value?.offlineSolo?.battleCount ?? 0) + (summary.value?.offlineTeam?.battleCount ?? 0)
  }
  return summary.value?.total?.battleCount ?? 0
})

const displayWinCount = computed(() => {
  const mode = privacy.value?.recordDisplayMode ?? 0
  if (mode === 1) {
    return (summary.value?.classMatchSolo?.winCount ?? 0) + (summary.value?.classMatchTeam?.winCount ?? 0)
  }
  if (mode === 2) {
    return (summary.value?.offlineSolo?.winCount ?? 0) + (summary.value?.offlineTeam?.winCount ?? 0)
  }
  return summary.value?.total?.winCount ?? 0
})

const displayWinRate = computed(() => formatRate(displayWinCount.value, displayBattleCount.value, 2))
const playerName = computed(() => (profile.value.userName?.trim() ? profile.value.userName : chipId.value))
const favouriteMsId = computed(() => favourites.value[0]?.msId ?? 0)

const favouriteMsName = computed(() => {
  if (!favouriteMsId.value) return t('sticker_none')
  const item = mobileSuits.value.find((x) => x.Id === favouriteMsId.value)
  return pickLocalizedValue(item, locale.value) || `MS ${favouriteMsId.value}`
})

const favouriteMsCardPath = computed(() => `/images/ms/infocard/${favouriteMsId.value}_0.webp`)

const soloClassPath = computed(() => {
  const solo = summary.value?.soloClass
  return solo && solo.classId > 0 ? classImage(solo.classId, solo.grade, false) : null
})

const teamClassPath = computed(() => {
  const team = summary.value?.teamClass
  return team && team.classId > 0 ? classImage(team.classId, team.grade, true) : null
})

const titleText = computed(() => profile.value.defaultTitle?.customText ?? '')
const titleImagePath = computed(() => `/images/player/title/${profile.value.defaultTitle?.textId ?? 0}.webp`)

const masteryClass = computed(() => {
  const mastery =
    summary.value?.mobileSuits?.find((x) => x.mstMobileSuitId === favouriteMsId.value)?.masteryPoint ?? 0
  return getMasteryClass(mastery)
})

async function load() {
  loading.value = true
  try {
    const code = auth.accessCode.trim()
    const chip = chipId.value.trim()
    if (!code || !chip) {
      return
    }

    const [msList, exportStatus, basicProf, lvProf, battleSum, favList, groupRes, privacyRes] = await Promise.all([
      catalog.load<LocalizedCatalogItem[]>('mobileSuits').catch(() => []),
      portalApi.getExportEnabled().catch(() => ({ enabled: false })),
      cardApi.getBasicDisplayProfile(code, chip).catch(() => ({})),
      cardApi.getPlayerLevelProfile(code, chip).catch(() => ({ playerLevel: 1, badgeId: 0 })),
      cardApi.getBattleSummary(code, chip).catch(() => null),
      cardApi.getAllFavouriteMs(code, chip).catch(() => []),
      portalApi.getMyGroup(code, chip).catch(() => null),
      portalApi.getPrivacy(code, chip).catch(() => null),
    ])

    mobileSuits.value = msList || []
    exportEnabled.value = Boolean(exportStatus?.enabled)
    profile.value = basicProf || {}
    playerLevel.value = lvProf || { playerLevel: 1, badgeId: 0 }
    summary.value = battleSum
    favourites.value = favList || []
    group.value = groupRes?.data ?? null
    privacy.value = privacyRes?.data ?? null
  } catch (e) {
    toast.error(e instanceof Error ? e.message : String(e))
  } finally {
    loading.value = false
  }
}

async function copyPlayerId() {
  try {
    await navigator.clipboard.writeText(chipId.value)
    toast.success(t('profile_id_copied'))
  } catch {
    toast.warning(chipId.value)
  }
}

function exportToLocal() {
  if (!auth.accessCode.trim() || !chipId.value.trim()) return
  downloadFile(portalApi.getExportDownloadUrl(auth.accessCode.trim(), chipId.value.trim()))
}

function openDeleteConfirm() {
  deleteStep.value = 1
}

function closeDeleteConfirm() {
  if (deleting.value) return
  deleteStep.value = 0
}

async function confirmDeleteCard() {
  if (deleting.value) return
  const cardId = auth.profile?.cardId ?? 0
  const code = auth.accessCode.trim()
  const chip = chipId.value.trim()
  if (cardId <= 0 || !code || !chip) {
    toast.error(t('card_delete_failed'))
    return
  }

  deleting.value = true
  try {
    const res = await cardApi.deleteCard({
      cardId,
      chipId: chip,
      accessCode: code,
    })
    if (res?.success) {
      deleteStep.value = 0
      toast.success(t('card_delete_success'))
      auth.logout()
      await router.replace('/')
    } else {
      toast.error(t('card_delete_failed'))
    }
  } catch (e) {
    toast.error(e instanceof Error ? e.message : t('card_delete_failed'))
  } finally {
    deleting.value = false
  }
}

onMounted(load)
watch(chipId, load)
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
    <div class="mx-auto w90 mb-m ds-fx">
      <RouterLink class="btn-base mr-ss" :to="`/Cards/Profile/${encodeURIComponent(chipId)}/settings`">
        {{ t('profile_setting') }}
      </RouterLink>
      <button type="button" class="btn-base ml-ss" @click="copyPlayerId">
        {{ t('s_copy_id') }}
      </button>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <div class="player-profile-wrap">
            <div class="player-profile-base">
              <img class="player-profile-ms-img" :src="favouriteMsCardPath" alt="" />
              <img class="player-profile-grad-img" src="/assets/infocard-DAF3jnkV.png" alt="" />
            </div>
            <div class="player-profile-area">
              <div class="name-class-wrap">
                <p class="ta-l fw-b name text-outline">{{ playerName }}</p>
                <div v-if="showPlayerLevel" class="player-lv-wrap">
                  <img
                    class="title-img"
                    :src="`/images/player/level/${Math.min(playerLevel.playerLevel, 1000)}.webp`"
                    alt=""
                  />
                  <img
                    v-if="playerLevel.badgeId > 0"
                    class="title-img"
                    :src="`/images/player/badge/${playerLevel.badgeId}.webp`"
                    alt=""
                  />
                </div>
              </div>
              <div class="player-id-wrap">
                <p class="player-id pb-ss fz-xs fz-xs-h text-outline fw-b">{{ chipId }}</p>
              </div>
              <div class="class-icon-solo">
                <img v-if="soloClassPath" class="class-img class-large-img" :src="soloClassPath" alt="" />
              </div>
              <div class="class-icon-team">
                <img v-if="teamClassPath" class="class-img class-large-img" :src="teamClassPath" alt="" />
              </div>
              <div v-if="showBattleRecord" class="total-battle-rec text-outline fw-b">
                <p class="ta-r num1">{{ displayBattleCount }}</p>
                <p class="ta-r num2">{{ displayWinCount }}</p>
                <p class="ta-r num3">{{ displayWinRate }}</p>
              </div>
              <div class="title-shogo-wrap">
                <div>
                  <p v-if="titleText.trim()" class="fw-b fz-m text-shogo">{{ titleText }}</p>
                  <img v-else class="title-img" :src="titleImagePath" alt="" />
                </div>
              </div>
              <div class="ms-neme">{{ favouriteMsName }}</div>
              <div class="mastery-wrap">
                <span class="mastery" :class="masteryClass"></span>
              </div>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <template v-if="showTeamInfo">
      <div v-if="group" class="box">
        <h3>
          <p class="col-stand fw-b">{{ t('profile_team_info') }}</p>
        </h3>
        <ul>
          <li class="item">
            <RouterLink
              :to="`/Group/Detail/${group.groupId}?from=${encodeURIComponent(`Cards/Profile/${chipId}`)}`"
              class="right-arrow"
            >
              <div class="group-tag-area">
                <div class="group-tag-bg-wrap">
                  <img src="/images/group/plate/1.webp" class="group-tag-bg" alt="" />
                </div>
                <div class="group-tag-wrap">
                  <div class="group-tag-lv">
                    <img :src="`/images/group/team_point/${groupPointLevel(group.totalGroupTagPoint)}.webp`" alt="" />
                  </div>
                  <div class="group-tag-emb-wrap">
                    <div v-if="group.emblemBaseId > 0" class="tag-emb-bg">
                      <img :src="`/images/group/background/${group.emblemBaseId}.webp`" alt="" />
                    </div>
                    <div v-if="group.emblemPartsId > 0" class="tag-emb-img">
                      <img :src="`/images/group/parts/${group.emblemPartsId}.webp`" alt="" />
                    </div>
                    <div v-if="group.emblemEffectId > 0" class="tag-emb-ef">
                      <img :src="`/images/group/effect/${group.emblemEffectId}.webp`" alt="" />
                    </div>
                  </div>
                  <div class="group-tag-name-wrap">
                    <p class="group-name">{{ group.name }}</p>
                    <p class="group-tag-nm"></p>
                  </div>
                </div>
              </div>
            </RouterLink>
          </li>
        </ul>
      </div>

      <div v-else class="box">
        <h3>
          <p class="col-stand fw-b">{{ t('profile_team_info') }}</p>
        </h3>
        <ul>
          <li class="item pa-m">
            <p class="fz-s">{{ t('profile_no_group') }}</p>
          </li>
        </ul>
      </div>
    </template>

    <div v-if="showFriendInfo" class="box">
      <ul>
        <li class="item">
          <RouterLink :to="`/Cards/Profile/${encodeURIComponent(chipId)}/friends`" class="right-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('friend_tab') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>

    <div v-if="showQqInfo" class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('profile_setting_qq') }}</p>
      </h3>
      <ul>
        <li class="item pa-m">
          <p class="fz-m fw-b">{{ privacy?.contactQq }}</p>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item pa-m">
          <div class="ds-fx">
            <button v-if="exportEnabled" type="button" class="btn-base mr-ss" @click="exportToLocal">
              {{ t('s_export_local') }}
            </button>
            <button
              type="button"
              class="btn-base denial"
              :class="exportEnabled ? 'ml-ss' : 'w100'"
              @click="openDeleteConfirm"
            >
              {{ t('card_delete_btn') }}
            </button>
          </div>
        </li>
      </ul>
    </div>

    <div v-if="deleteStep > 0" class="delete-modal-backdrop" @click.self="closeDeleteConfirm">
      <div class="floating-menu-panel delete-modal-panel" role="dialog" aria-modal="true">
        <template v-if="deleteStep === 1">
          <p class="delete-modal-title">{{ t('card_delete_confirm_title_1') }}</p>
          <p class="delete-modal-desc">{{ t('card_delete_confirm_desc_1') }}</p>
          <div class="ds-fx mt-m">
            <button type="button" class="btn-base mr-ss" @click="closeDeleteConfirm">
              {{ t('s_cancel') }}
            </button>
            <button type="button" class="btn-base denial ml-ss" @click="deleteStep = 2">
              {{ t('card_delete_next') }}
            </button>
          </div>
        </template>
        <template v-else>
          <p class="delete-modal-title">{{ t('card_delete_confirm_title_2') }}</p>
          <p class="delete-modal-desc">
            {{ t('card_delete_confirm_desc_2') }}
          </p>
          <p class="delete-modal-target">{{ playerName }} ({{ chipId }})</p>
          <div class="ds-fx mt-m">
            <button type="button" class="btn-base mr-ss" :disabled="deleting" @click="closeDeleteConfirm">
              {{ t('s_cancel') }}
            </button>
            <button type="button" class="btn-base denial ml-ss" :disabled="deleting" @click="confirmDeleteCard">
              {{ deleting ? '...' : t('card_delete_confirm_final') }}
            </button>
          </div>
        </template>
      </div>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>

<style scoped>
.delete-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 1200;
  background: rgba(0, 0, 0, 0.72);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.delete-modal-panel {
  width: min(92vw, 400px);
  padding: 20px 18px;
  text-align: center;
  color: #ffffff;
}

.delete-modal-title {
  font-size: 16px;
  font-weight: 700;
  color: #ff6b6b;
  margin-bottom: 10px;
}

.delete-modal-desc {
  font-size: 13px;
  line-height: 1.6;
  color: #ffffff;
}

.delete-modal-target {
  margin-top: 10px;
  padding: 6px 10px;
  border-radius: 4px;
  background: rgba(255, 80, 80, 0.16);
  border: 1px solid rgba(255, 107, 107, 0.45);
  font-size: 13px;
  font-weight: 700;
  color: #ffd0d0;
  word-break: break-all;
}
</style>
