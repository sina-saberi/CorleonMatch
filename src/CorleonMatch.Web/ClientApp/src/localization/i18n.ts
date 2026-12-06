import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import { en } from './en'
import { fa } from './fa'

export type AppLanguage = 'en' | 'fa'
const storageKey = 'corleonmatch.language'

export function resolveLanguage(language: string | undefined): AppLanguage {
  return language?.toLowerCase().split('-')[0] === 'fa' ? 'fa' : 'en'
}

function initialLanguage(): AppLanguage {
  try {
    return resolveLanguage(localStorage.getItem(storageKey) ?? undefined)
  } catch {
    return 'en'
  }
}

function applyLanguage(language: string) {
  const resolved = resolveLanguage(language)
  document.documentElement.lang = resolved
  document.documentElement.dir = resolved === 'fa' ? 'rtl' : 'ltr'
  try {
    localStorage.setItem(storageKey, resolved)
  } catch {
    // Localization still works when browser storage is unavailable.
  }
}

i18n.on('languageChanged', applyLanguage)

export const localizationReady = i18n.use(initReactI18next).init({
  resources: { en: { translation: en }, fa: { translation: fa } },
  lng: initialLanguage(),
  fallbackLng: 'en',
  supportedLngs: ['en', 'fa'],
  interpolation: { escapeValue: false },
  react: { useSuspense: false },
}).then(() => applyLanguage(i18n.resolvedLanguage ?? 'en'))

export default i18n
