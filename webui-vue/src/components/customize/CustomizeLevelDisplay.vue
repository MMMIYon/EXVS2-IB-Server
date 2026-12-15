<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BasicProfileFull, PlayerLevelProfileFull } from '@/api/customize'
import OfficialPlayerLevel from '@/components/OfficialPlayerLevel.vue'

const props = defineProps<{
  profile: BasicProfileFull
  playerLevel: PlayerLevelProfileFull
  saving?: boolean
}>()

const emit = defineEmits<{
  save: []
}>()

const { t } = useI18n()

const openDisplay = computed({
  get: () => (props.profile.openEchelon ?? 0) !== 0,
  set: (v: boolean) => {
    props.profile.openEchelon = v ? 1 : 0
  },
})

const targetExp = computed(() => props.playerLevel.expRequirement?.round1Exp ?? 0)
const currentExp = computed(() => props.playerLevel.currentExp ?? 0)
const expPct = computed(() => (targetExp.value === 0 ? 0 : Math.min(100, (100 * currentExp.value) / targetExp.value)))
</script>

<template>
  <div class="box">
    <h3 class="col-stand fw-b">{{ t('playerlevel_section') }}</h3>
    <ul>
      <li class="item pa-m">
        <div class="check-onoff level-display-switch">
          <label class="level-display-switch-label">
            <span class="label-txt fz-l">{{ t('playerleveldisplay') }}</span>
            <input v-model="openDisplay" type="checkbox" />
            <span class="label"></span>
          </label>
        </div>
      </li>
      <li class="item pa-m">
        <div class="official-subpanel">
          <div class="official-subpanel-title">{{ t('player_level_info') }}</div>
          <div class="official-subpanel-body">
            <div class="official-levelrow">
              <OfficialPlayerLevel :player-level-id="props.playerLevel.playerLevel" :badge-id="props.playerLevel.badgeId" />
            </div>
            <div class="official-expbar">
              <div class="official-expbar-fill" :style="{ width: `${expPct.toFixed(2)}%` }"></div>
            </div>
            <div class="official-expbar-text">EXP: {{ currentExp }} / {{ targetExp }}</div>
          </div>
        </div>
      </li>
      <li class="item pa-m">
        <button type="button" class="btn-base" :disabled="props.saving" @click="emit('save')">
          {{ t('s_save') }}
        </button>
      </li>
    </ul>
  </div>
</template>

<style scoped>
.level-display-switch-label {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
  cursor: pointer;
}
</style>
