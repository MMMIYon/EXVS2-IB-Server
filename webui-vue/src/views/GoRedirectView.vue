<script setup lang="ts">
import { onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

onMounted(async () => {
  const card = await auth.loadCurrentCard(true)
  if (!card || card.cardId === 0) {
    await router.replace('/SingularCardLogin')
    return
  }

  const chip = encodeURIComponent(card.chipId)
  const target = String(route.params.target || '')

  const destinationMap: Record<string, string> = {
    results: `/Cards/ViewDetail/${chip}`,
    'battle-records': `/Cards/BattleRecords/${chip}`,
    basic: `/Cards/Customize/${chip}/basic`,
    customize: `/Cards/Customize/${chip}/customize`,
    gamepad: `/Cards/Customize/${chip}/gamepad`,
    profile: `/Cards/Profile/${chip}`,
    leveldisplay: `/Cards/Customize/${chip}/leveldisplay`,
    routebattle: `/Cards/Customize/${chip}/routebattle`,
    screenshots: '/Screenshots',
    menu: '/',
  }

  await router.replace(destinationMap[target] || '/')
})
</script>

<template>
  <div class="box">
    <h3>
      <p>Loading...</p>
    </h3>
    <ul>
      <li class="pa-m">...</li>
    </ul>
  </div>
</template>
