import { defineStore } from 'pinia'
import { computed, ref } from 'vue'

export type ToastSeverity = 'info' | 'success' | 'warning' | 'error'

export interface ToastOptions {
  backTo?: string
  onBack?: () => void
  backLabel?: string
}

export interface ToastMessage {
  id: number
  text: string
  severity: ToastSeverity
  backTo?: string
  onBack?: () => void
  backLabel?: string
}

let nextToastId = 1

export const useToastStore = defineStore('toast', () => {
  const items = ref<ToastMessage[]>([])

  const current = computed<ToastMessage | null>(() =>
    items.value.length > 0 ? items.value[items.value.length - 1] : null,
  )

  function push(text: string, severity: ToastSeverity = 'info', options?: ToastOptions) {
    const id = nextToastId++
    items.value.push({
      id,
      text,
      severity,
      backTo: options?.backTo,
      onBack: options?.onBack,
      backLabel: options?.backLabel,
    })
    return id
  }

  function remove(id: number) {
    items.value = items.value.filter((t) => t.id !== id)
  }

  function clear() {
    items.value = []
  }

  return {
    items,
    current,
    push,
    remove,
    clear,
    info: (text: string, options?: ToastOptions) => push(text, 'info', options),
    success: (text: string, options?: ToastOptions) => push(text, 'success', options),
    warning: (text: string, options?: ToastOptions) => push(text, 'warning', options),
    error: (text: string, options?: ToastOptions) => push(text, 'error', options),
  }
})
