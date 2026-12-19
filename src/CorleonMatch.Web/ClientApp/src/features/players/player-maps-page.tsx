import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'

export function PlayerMapsPage() {
  const {t}=useTranslation()
  return <Card className="border p-6 text-center text-sm text-muted-foreground ring-0">{t('dashboard.dataUnavailable')}</Card>
}
