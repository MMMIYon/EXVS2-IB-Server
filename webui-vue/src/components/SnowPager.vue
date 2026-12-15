<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(
  defineProps<{
    page: number
    pageCount: number
  }>(),
  { page: 1, pageCount: 1 },
)

const emit = defineEmits<{
  'update:page': [page: number]
}>()

const WINDOW_SIZE = 5

const visiblePages = computed(() => {
  const count = Math.min(WINDOW_SIZE, props.pageCount)
  const start = Math.max(1, Math.min(props.page - Math.floor(WINDOW_SIZE / 2), props.pageCount - count + 1))
  return Array.from({ length: count }, (_, idx) => start + idx)
})

function select(target: number) {
  if (target < 1 || target > props.pageCount || target === props.page) return
  emit('update:page', target)
}
</script>

<template>
  <div v-if="props.pageCount > 1" class="page-send">
    <ul class="clearfix">
      <li>
        <a href="#" :class="{ disabled: props.page <= 1 }" @click.prevent="select(1)">&lt;&lt;</a>
      </li>
      <li>
        <a href="#" :class="{ disabled: props.page <= 1 }" @click.prevent="select(props.page - 1)">&lt;</a>
      </li>
      <li v-for="p in visiblePages" :key="p">
        <a href="#" :class="{ active: props.page === p }" @click.prevent="select(p)">{{ p }}</a>
      </li>
      <li>
        <a href="#" :class="{ disabled: props.page >= props.pageCount }" @click.prevent="select(props.page + 1)">&gt;</a>
      </li>
      <li>
        <a href="#" :class="{ disabled: props.page >= props.pageCount }" @click.prevent="select(props.pageCount)">&gt;&gt;</a>
      </li>
    </ul>
  </div>
</template>
