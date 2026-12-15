<script setup lang="ts">
import { computed } from 'vue'

const DEFAULT_PALETTE = ['#00c8e6', '#35c07a', '#f5a623', '#ff5b5b', '#9b7bff']

const props = withDefaults(
  defineProps<{
    values: number[]
    colors?: string[]
    centerText?: string
    size?: number
  }>(),
  {
    values: () => [],
    size: 132,
  },
)

const total = computed(() => props.values.reduce((sum, v) => sum + (v > 0 ? v : 0), 0))

const gradient = computed(() => {
  if (total.value <= 0) {
    return 'conic-gradient(rgba(0, 200, 230, 0.12) 0% 100%)'
  }

  const stops: string[] = []
  let acc = 0
  props.values.forEach((value, idx) => {
    if (value <= 0) return
    const from = (acc / total.value) * 100
    acc += value
    const to = (acc / total.value) * 100
    const color = props.colors?.[idx] || DEFAULT_PALETTE[idx % DEFAULT_PALETTE.length]
    stops.push(`${color} ${from.toFixed(2)}% ${to.toFixed(2)}%`)
  })

  return stops.length === 0
    ? 'conic-gradient(rgba(0, 200, 230, 0.12) 0% 100%)'
    : `conic-gradient(${stops.join(', ')})`
})

const ringStyle = computed(() => ({
  maxWidth: `${props.size}px`,
  background: gradient.value,
}))
</script>

<template>
  <div class="official-donut" :style="ringStyle">
    <span class="official-donut-hole"></span>
    <span v-if="props.centerText" class="official-donut-center">{{ props.centerText }}</span>
    <span v-else-if="total <= 0" class="official-donut-center official-donut-empty">—</span>
  </div>
</template>
