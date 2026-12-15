<script setup lang="ts">
import { useI18n } from 'vue-i18n'

const { t } = useI18n()
</script>

<template>
  <h2>
    <p class="header-title"><span class="category-icon2 ranking"></span>{{ t('s_ranking') }}</p>
  </h2>

  <div class="box">
    <ul>
      <li class="item">
        <RouterLink to="/Ranking/spot" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">店内综合</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/class-match" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">段位战</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/extreme" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">Extreme ∞</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/group" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">团队</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/ms-rate" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">{{ t('server_mobile_suit_usages') }}</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/ms-mastery" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">机体熟练度</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/route-score" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">VS.路线战高分</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/Ranking/route-time" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">VS.路线战竞速</p></RouterLink>
      </li>
      <li class="item">
        <RouterLink to="/ServerPlayerLevelRanks" class="right-arrow"><p class="fz-l fw-b col-stand pa-s">{{ t('server_player_level_ranks') }}</p></RouterLink>
      </li>
    </ul>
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
