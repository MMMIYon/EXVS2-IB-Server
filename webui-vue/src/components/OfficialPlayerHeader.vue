<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import type { OfficialPlayerHeaderDto } from '@/api/records'
import OfficialPlayerLevel from './OfficialPlayerLevel.vue'
import { useCatalogStore } from '@/stores/catalog'
import { classPlateImage, resolveMsFamiliarityId } from '@/utils/battleRecordStats'
import { formatRate, pickLocalizedValue, type LocalizedCatalogItem } from '@/utils/gameFormat'

const props = defineProps<{
  header: OfficialPlayerHeaderDto
}>()

const { locale } = useI18n()
const catalog = useCatalogStore()

const mobileSuits = ref<LocalizedCatalogItem[]>([])
const familiarity = ref<Array<{ Id: number; MinimumPoint: number }>>([])
const useFallbackMsImg = ref(false)

onMounted(async () => {
  const [ms, fam] = await Promise.all([
    catalog.load<LocalizedCatalogItem[]>('mobileSuits').catch(() => []),
    catalog.load<Array<{ Id: number; MinimumPoint: number }>>('mobileSuitFamiliarity').catch(() => []),
  ])
  mobileSuits.value = ms || []
  familiarity.value = fam || []
})

const msImgSrc = computed(() =>
  useFallbackMsImg.value
    ? `/images/ms/icon/${props.header.favouriteMsId}_0.webp`
    : `/images/ms/recordcard/${props.header.favouriteMsId}_0.webp`,
)

const mobileSuitName = computed(() => {
  const item = mobileSuits.value.find((x) => x.Id === props.header.favouriteMsId)
  return pickLocalizedValue(item, locale.value) || `MS ${props.header.favouriteMsId}`
})

const masteryImagePath = computed(() => {
  const id = resolveMsFamiliarityId(familiarity.value, props.header.masteryPoint)
  return `/images/ms/mastery/${id}.webp`
})

const overallRate = computed(() => formatRate(props.header.totalWin, props.header.totalBattle, 1))
const msRate = computed(() => formatRate(props.header.msWin, props.header.msBattle, 1))
const soloPlate = computed(() => classPlateImage(props.header.soloClassId, props.header.soloGrade, false))
const teamPlate = computed(() => classPlateImage(props.header.teamClassId, props.header.teamGrade, true))
</script>

<template>
  <div class="myp-player-wrap official-header">
    <div class="official-header-art">
      <img
        class="official-header-ms"
        :src="msImgSrc"
        alt=""
        data-hide-on-error="false"
        @error="useFallbackMsImg = true"
      />
    </div>

    <div class="myp-player-data">
      <div class="myp-player-id">
        <span class="fw-b myp-player-id-num">{{ props.header.chipId }}</span>
      </div>
      <div class="myp-name-class-wrap">
        <span class="myp-name fz-s fw-b">{{ props.header.userName }}</span>
      </div>
      <div class="myp-class-wrap">
        <OfficialPlayerLevel
          :player-level-id="props.header.playerLevelId"
          :badge-id="props.header.badgeId"
          extra-class="title-plv-wrap official-header-plv"
        />
      </div>
    </div>

    <div class="myp-record-title-wrap">
      <div class="num1 ta-r">{{ props.header.totalBattle }}</div>
      <div class="num2 ta-r">{{ props.header.totalWin }}</div>
      <div class="num3 ta-r">{{ overallRate }}</div>
      <div class="myp-record-title">
        <div class="ds-fx fx-va-c">
          <div class="class-wrap">
            <img class="official-header-class-img" :src="soloPlate" alt="SOLO" />
          </div>
          <div class="class-wrap">
            <img class="official-header-class-img" :src="teamPlate" alt="TEAM" />
          </div>
        </div>
      </div>
    </div>

    <div class="myp-name-mastery">
      <div class="myp-ms-name-img">
        <span class="official-header-ms-name">{{ mobileSuitName }}</span>
      </div>
      <img class="official-header-mastery" :src="masteryImagePath" alt="" />
      <div class="num1 ta-r">{{ props.header.msBattle }}</div>
      <div class="num2 ta-r">{{ props.header.msWin }}</div>
      <div class="num3 ta-r">{{ msRate }}</div>
    </div>
  </div>
</template>
