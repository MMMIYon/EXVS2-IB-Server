import { defineStore } from 'pinia'
import { ref } from 'vue'

export const useImageZoomStore = defineStore('imageZoom', () => {
  const src = ref<string | null>(null)
  const alt = ref<string>('')

  function open(imageSrc: string, imageAlt = '') {
    src.value = imageSrc
    alt.value = imageAlt
  }

  function close() {
    src.value = null
    alt.value = ''
  }

  return {
    src,
    alt,
    open,
    close,
  }
})
