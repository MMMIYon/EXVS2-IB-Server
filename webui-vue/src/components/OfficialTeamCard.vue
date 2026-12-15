<script setup lang="ts">
import { computed } from 'vue'
import OfficialPlayerLevel from './OfficialPlayerLevel.vue'
import { classImage, formatRate, formatTimestamp, groupPointLevel } from '@/utils/gameFormat'

const props = withDefaults(
  defineProps<{
    partnerMsId?: number
    partnerName?: string
    playerLevel?: number
    badgeId?: number
    openPlayerLevel?: boolean
    soloClassId?: number
    soloGrade?: number
    teamClassId?: number
    teamGrade?: number
    partnerWin?: number
    partnerLose?: number
    lastPlayedAt?: number
    teamName?: string
    teamWin?: number
    teamLose?: number
    onlineTag?: boolean
    groupTagPoint?: number
    isGroup?: boolean
    isLeader?: boolean
    hideTeamSection?: boolean
  }>(),
  {
    partnerMsId: 0,
    partnerName: '',
    playerLevel: 1,
    badgeId: 0,
    openPlayerLevel: true,
    soloClassId: 1,
    soloGrade: 1,
    teamClassId: 1,
    teamGrade: 1,
    partnerWin: 0,
    partnerLose: 0,
    lastPlayedAt: 0,
    teamName: '',
    teamWin: 0,
    teamLose: 0,
    onlineTag: false,
    groupTagPoint: 0,
    isGroup: false,
    isLeader: false,
    hideTeamSection: false,
  },
)

const soloImg = computed(() => classImage(props.soloClassId, props.soloGrade, false))
const teamImg = computed(() => classImage(props.teamClassId, props.teamGrade, true))
const partnerTotal = computed(() => props.partnerWin + props.partnerLose)
const teamTotal = computed(() => Math.max(0, props.teamWin + props.teamLose))
</script>

<template>
  <div>
    <div class="ds-fx fx-va-s">
      <div class="w20 pos-rel">
        <img :src="`/images/ms/icon/${props.partnerMsId}_0.webp`" class="lazy item-icon-img" alt="" />
      </div>
      <div class="w75 ta-r mr-ss">
        <div class="ds-fx fx-va-s fx-hz-e">
          <p v-if="props.isGroup" class="status-badge fz-xs mr-ss" :class="{ unset: props.isLeader }">
            {{ props.isLeader ? '队长' : '成员' }}
          </p>
          <p class="fz-s fw-b">{{ props.partnerName }}</p>
        </div>
        <div v-if="props.openPlayerLevel" class="ds-fx fx-va-c">
          <div class="w65"></div>
          <div class="w35">
            <OfficialPlayerLevel :player-level-id="props.playerLevel" :badge-id="props.badgeId" extra-class="mb-ss" />
          </div>
        </div>
        <div>
          <img v-if="soloImg" :src="soloImg" class="lazy class-img mr-ss" alt="" />
          <img v-if="teamImg" :src="teamImg" class="lazy class-img" alt="" />
        </div>
        <div class="ta-r fz-s">
          {{ partnerTotal.toLocaleString() }}<span class="col-sub fz-s">战</span>
          {{ props.partnerWin.toLocaleString() }}<span class="col-sub fz-s">胜</span>
          {{ formatRate(props.partnerWin, partnerTotal, 1) }}<span class="col-sub fz-s">％</span>
        </div>
        <div v-if="props.lastPlayedAt > 0" class="ta-r fz-ss">
          <span class="col-stand">最后登录时间</span>：<span>{{ formatTimestamp(props.lastPlayedAt) }}</span>
        </div>
      </div>
    </div>

    <div v-if="!props.hideTeamSection" class="pt-l">
      <p v-if="props.teamName && props.teamName.trim()" class="w90 tag-name fz-s mb-ss mx-auto ta-c">
        {{ props.teamName }}
      </p>
      <div class="ta-r fz-l">
        {{ teamTotal.toLocaleString() }}<span class="col-sub fz-s">战</span>
        {{ props.teamWin.toLocaleString() }}<span class="col-sub fz-s">胜</span>
        {{ formatRate(Math.max(0, props.teamWin), teamTotal, 1) }}<span class="col-sub fz-s">％</span>
      </div>
      <div v-if="!props.isGroup" class="ds-fx fx-hz-e fx-va-b mt-ss">
        <p class="fz-s ml-ss">店外队伍：</p>
        <div class="tag-badge tag-badge-2 fz-ss" :class="props.onlineTag ? 'connect' : 'disconnect'">
          {{ props.onlineTag ? '设置' : '未设置' }}&nbsp;&nbsp;<span class="picon-wrap"><span class="picon"></span></span>
        </div>
      </div>
      <div v-else class="ta-r mt-ss">
        <img :src="`/images/group/team_point/${groupPointLevel(props.groupTagPoint)}.webp`" class="lazy class-img" alt="" />
      </div>
    </div>
  </div>
</template>
