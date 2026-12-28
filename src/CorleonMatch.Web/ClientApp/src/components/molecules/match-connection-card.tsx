import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Input } from '@/components/ui/input'

export function MatchConnectionCard({ endpoint }: { endpoint: string }) {
  const { t } = useTranslation()
  const id = useId()
  return <Card className="min-w-0 gap-2 border p-3 ring-0">
    <label htmlFor={id} className="text-sm font-medium">{t('gameAdmission.connectCommand')}</label>
    <Input id={id} dir="ltr" readOnly value={'connect ' + endpoint} onFocus={event => event.target.select()} />
    <p className="text-xs text-muted-foreground">{t('gameAdmission.connectHint')}</p>
  </Card>
}
