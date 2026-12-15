<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { http } from '@/api/http'
import OfficialPlayerLevel from '@/components/OfficialPlayerLevel.vue'
import { formatRate } from '@/utils/gameFormat'

interface PlayerLevelRankItem {
  rank: number
  userName: string
  favouriteMsId: number
  playerLevelId: number
  badgeId: number
  playerExp: number
  totalWin: number
  totalLose: number
}

interface PlayerLevelRankData {
  playerLevelRanks: PlayerLevelRankItem[]
  expRequirement?: {
    round1Exp: number
  }
}

const { t } = useI18n()

const loading = ref(true)
const error = ref<string | null>(null)
const rankData = ref<PlayerLevelRankData>({ playerLevelRanks: [] })

function ordinalSuffix(rank: number): string {
  const mod100 = rank % 100
  if (mod100 === 11 || mod100 === 12 || mod100 === 13) return 'th'
  const mod10 = rank % 10
  if (mod10 === 1) return 'st'
  if (mod10 === 2) return 'nd'
  if (mod10 === 3) return 'rd'
  return 'th'
}

onMounted(async () => {
  try {
    rankData.value = await http.get<PlayerLevelRankData>('/ui/rank/player-level-rank/getPlayerLevelRanks')
  } catch (e) {
    error.value = e instanceof Error ? e.message : String(e)
  } finally {
    loading.value = false
  }
})
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon ranking"></span>{{ t('server_player_level_ranks') }}</p>
  </h2>

  <div v-if="error" class="box">
    <h3><p>Error</p></h3>
    <ul><li class="item pa-m">{{ error }}</li></ul>
  </div>

  <div v-else-if="loading" class="box">
    <h3><p>Loading...</p></h3>
    <ul><li class="item pa-m">...</li></ul>
  </div>

  <template v-else>
    <div class="box">
      <h3>
        <p class="col-stand fw-b">{{ t('server_player_level_ranks') }}</p>
      </h3>
      <ul>
        <li v-if="t('server_player_level_ranks_note')" class="item pa-m fz-xs col-sub">
          {{ t('server_player_level_ranks_note') }}
        </li>
        <li v-if="!rankData.playerLevelRanks?.length" class="item pa-m">
          <p class="fz-s ta-c">暂无排行数据</p>
        </li>
        <li
          v-for="rank in rankData.playerLevelRanks"
          v-else
          :key="rank.rank"
          class="item"
          :class="rank.rank >= 1 && rank.rank <= 3 ? `rank-band${rank.rank}` : 'rank-band0'"
        >
          <div class="pa-m">
            <template v-if="rank.rank >= 1 && rank.rank <= 3">
              <div class="ds-fx fx-va-c fx-hz-s">
                <div class="w20">
                  <img class="lazy ranking-img" :src="`/images/ui/rank${rank.rank}.png`" :alt="String(rank.rank)" />
                </div>
              </div>
              <div class="ds-fx fx-va-s fx-hz-s">
                <div class="w20 mr-ss">
                  <div><img :src="`/images/ms/icon/${rank.favouriteMsId}_0.webp`" class="lazy item-icon-img" alt="" /></div>
                </div>
                <div class="w80">
                  <div class="prompt-area"><p class="fz-s ellipsis">{{ rank.userName }}</p></div>
                  <div class="rank-official-detail">
                    <div class="rank-official-plv-col">
                      <div class="rank-official-plv">
                        <OfficialPlayerLevel :player-level-id="rank.playerLevelId" :badge-id="rank.badgeId" />
                      </div>
                      <p class="fz-xs col-sub rank-official-exp">
                        EXP: {{ rank.playerExp.toLocaleString() }} / {{ (rankData.expRequirement?.round1Exp ?? 0).toLocaleString() }}
                      </p>
                    </div>
                    <div class="rank-official-stats fz-xs col-sub">
                      {{ rank.totalWin.toLocaleString() }}胜 / {{ (rank.totalWin + rank.totalLose).toLocaleString() }}战 /
                      {{ formatRate(rank.totalWin, rank.totalWin + rank.totalLose, 1) }}％
                    </div>
                  </div>
                </div>
              </div>
            </template>

            <div v-else class="ds-fx fx-va-c fx-hz-s">
              <div class="w20 ta-r mr-ss">
                <span class="ranking0 fz-xl fw-b italic">{{ rank.rank }}</span><span class="fz-s">{{ ordinalSuffix(rank.rank) }}</span>
              </div>
              <div class="w80">
                <div class="prompt-area"><p class="fz-s ellipsis">{{ rank.userName }}</p></div>
                <div class="rank-official-detail">
                  <div class="rank-official-plv">
                    <OfficialPlayerLevel :player-level-id="rank.playerLevelId" :badge-id="rank.badgeId" />
                  </div>
                  <div class="rank-official-stats fz-xs col-sub">
                    {{ rank.totalWin.toLocaleString() }}胜 / {{ (rank.totalWin + rank.totalLose).toLocaleString() }}战 /
                    {{ formatRate(rank.totalWin, rank.totalWin + rank.totalLose, 1) }}％
                  </div>
                </div>
              </div>
            </div>
          </div>
        </li>
      </ul>
    </div>

    <div class="box">
      <ul>
        <li class="item">
          <RouterLink to="/Ranking" class="left-arrow">
            <p class="fz-l fw-b col-stand pa-s">{{ t('s_back') }}</p>
          </RouterLink>
        </li>
      </ul>
    </div>
  </template>
</template>
