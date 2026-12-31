import { Languages } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { resolveLanguage } from '@/localization/i18n'

export function LanguageSwitcher({ expanded = false }: { expanded?: boolean } = {}) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const next = language === 'fa' ? 'en' : 'fa'

  return (
    <Button variant="ghost" size={expanded ? 'default' : 'sm'} onClick={() => void i18n.changeLanguage(next)}
      aria-label={t('common.changeLanguage')} title={t('common.changeLanguage')} className={expanded ? 'w-full justify-start' : 'shrink-0'}>
      <Languages className="size-4" aria-hidden="true" />
      {expanded ? <span>{t('common.changeLanguage')}</span> : <span lang={next} dir="ltr">{next === 'fa' ? 'FA' : 'EN'}</span>}
    </Button>
  )
}
