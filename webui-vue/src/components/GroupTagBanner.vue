<script setup lang="ts">
import { groupPointLevel } from '@/utils/gameFormat'

defineProps<{
  name: string
  totalGroupTagPoint?: number
  emblemBaseId?: number
  emblemPartsId?: number
  emblemEffectId?: number
}>()
</script>

<template>
  <div class="group-tag-area">
    <div class="group-tag-bg-wrap">
      <img src="/images/group/plate/1.webp" class="group-tag-bg" alt="" />
    </div>
    <div class="group-tag-wrap">
      <div class="group-tag-lv">
        <img :src="`/images/group/team_point/${groupPointLevel(totalGroupTagPoint ?? 0)}.webp`" alt="" />
      </div>
      <div class="group-tag-emb-wrap">
        <div v-if="(emblemBaseId ?? 0) > 0" class="tag-emb-bg">
          <img :src="`/images/group/background/${emblemBaseId}.webp`" alt="" />
        </div>
        <div v-if="(emblemPartsId ?? 0) > 0" class="tag-emb-img">
          <img :src="`/images/group/parts/${emblemPartsId}.webp`" alt="" />
        </div>
        <div v-if="(emblemEffectId ?? 0) > 0" class="tag-emb-ef">
          <img :src="`/images/group/effect/${emblemEffectId}.webp`" alt="" />
        </div>
      </div>
      <div class="group-tag-name-wrap">
        <p class="group-name">{{ name }}</p>
        <p class="group-tag-nm"></p>
      </div>
    </div>
  </div>
</template>
