import { Languages } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { resolveLanguage } from '@/localization/i18n'

export function LanguageSwitcher() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const next = language === 'fa' ? 'en' : 'fa'

  return (
    <Button variant="ghost" size="sm" onClick={() => void i18n.changeLanguage(next)}
      aria-label={t('common.changeLanguage')} title={t('common.changeLanguage')} className="shrink-0">
      <Languages className="size-4" aria-hidden="true" />
      <span lang={next} dir="ltr">{next === 'fa' ? 'FA' : 'EN'}</span>
    </Button>
  )
}
