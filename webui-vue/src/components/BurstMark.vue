<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    burstType?: number
    extraClass?: string
  }>(),
  {
    burstType: 0,
    extraClass: '',
  },
)

/**
 * 精灵图格子顺序：0=S、1=E、2=F、3=无、4=?（锁定）。
 * 数据库编号：0=Extend(E)、1=Fighting(F)、2=Shooting(S)。
 */
const spriteIndex = computed(() => {
  switch (props.burstType) {
    case 0:
      return 1
    case 1:
      return 2
    case 2:
      return 0
    case 3:
      return 3
    case 4:
      return 4
    default:
      return 3
  }
})
</script>

<template>
  <div
    class="official-burst-mark"
    :class="props.extraClass"
    :style="{ backgroundPosition: `-${spriteIndex * 44}px 0` }"
  ></div>
</template>
