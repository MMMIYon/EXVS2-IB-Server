<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import type { FavouriteMs } from '@/api/types'

const props = defineProps<{
  chipId: string
  favourites: FavouriteMs[]
}>()

const { t } = useI18n()
const router = useRouter()

const SLOT_COUNT = 18

function slotLabel(slot: number): string {
  return slot === 0 ? '主' : `副${slot}`
}

function openMsSticker(msId: number) {
  if (!msId) return
  router.push(`/Cards/Customize/${encodeURIComponent(props.chipId)}/mssticker?ms=${msId}`)
}

function openDefaultSticker() {
  router.push(`/Cards/Customize/${encodeURIComponent(props.chipId)}/sticker`)
}
</script>

<template>
  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('sticker_fav_title') }}</p></h3>
    <ul>
      <div class="ms-favorite-list ds-fx fx-wrap">
        <div
          v-for="i in SLOT_COUNT"
          :key="i - 1"
          class="item pa-s"
          :class="{ 'has-data': (props.favourites[i - 1]?.msId ?? 0) > 0 }"
        >
          <p class="status-badge mt-s mb-ss fz-ss">{{ slotLabel(i - 1) }}</p>
          <img
            :src="`/images/ms/icon/${props.favourites[i - 1]?.msId ?? 0}_0.webp`"
            alt=""
            class="lazy item-icon-img"
            :class="{ 'no-image': !(props.favourites[i - 1]?.msId) }"
          />
          <button
            type="button"
            class="btn-base thin"
            :class="{ disabled: !(props.favourites[i - 1]?.msId) }"
            :disabled="!(props.favourites[i - 1]?.msId)"
            @click="openMsSticker(props.favourites[i - 1]?.msId ?? 0)"
          >
            {{ t('marker_set') }}
          </button>
        </div>
      </div>
      <div class="item px-m py-l"></div>
    </ul>
  </div>

  <div class="box">
    <h3><p class="col-stand fw-b">{{ t('sticker_common_title') }}</p></h3>
    <ul>
      <li class="item pa-m">
        <button type="button" class="btn-base w100" @click="openDefaultSticker">
          {{ t('marker_set') }}
        </button>
      </li>
    </ul>
  </div>
</template>
