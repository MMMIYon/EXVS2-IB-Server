import { createI18n } from 'vue-i18n'
import enUS from '@/locales/en-US.json'
import ja from '@/locales/ja.json'
import zhHans from '@/locales/zh-Hans.json'
import zhHant from '@/locales/zh-Hant.json'
import zhHantTW from '@/locales/zh-Hant-TW.json'

export type SupportedLocale = 'en-US' | 'zh-Hans' | 'zh-Hant' | 'zh-Hant-TW' | 'ja'

export const SUPPORTED_LOCALES: Array<{ code: SupportedLocale; label: string }> = [
  { code: 'en-US', label: 'English' },
  { code: 'zh-Hans', label: '中文' },
  { code: 'zh-Hant', label: '繁體中文1' },
  { code: 'zh-Hant-TW', label: '繁體中文2' },
  { code: 'ja', label: '日本語 (WIP)' },
]

// 复用 Blazor 版本的 localStorage key，确保切换前端后用户的语言偏好无缝保留
const CULTURE_STORAGE_KEY = 'BlazorCulture'

function isSupportedLocale(value: string | null): value is SupportedLocale {
  return SUPPORTED_LOCALES.some((item) => item.code === value)
}

export function getSavedLocale(): SupportedLocale {
  try {
    const saved = localStorage.getItem(CULTURE_STORAGE_KEY)
    if (isSupportedLocale(saved)) {
      return saved
    }
  } catch {
    // ignore storage errors
  }
  return 'zh-Hans'
}

export function saveLocale(locale: SupportedLocale): void {
  try {
    localStorage.setItem(CULTURE_STORAGE_KEY, locale)
  } catch {
    // ignore storage errors
  }
  document.documentElement.lang = locale
}

const initialLocale = getSavedLocale()
document.documentElement.lang = initialLocale

export const i18n = createI18n({
  legacy: false,
  locale: initialLocale,
  fallbackLocale: 'en-US',
  messages: {
    'en-US': enUS,
    'zh-Hans': zhHans,
    'zh-Hant': zhHant,
    'zh-Hant-TW': zhHantTW,
    ja,
  },
})

export function setAppLocale(locale: SupportedLocale): void {
  i18n.global.locale.value = locale
  saveLocale(locale)
}
