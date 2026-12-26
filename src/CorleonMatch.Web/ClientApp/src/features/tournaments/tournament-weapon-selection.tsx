import { Ban, Crosshair, ShieldCheck, ShieldBan } from 'lucide-react'
import { useController, useFormContext } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { FieldError } from '@/components/ui/field'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { cn } from '@/lib/utils'
import { weaponCatalog, weaponCategories } from '@/constants/game-catalog'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentWeaponSelection({ standalone }: { standalone?: boolean }) {
  const { t, i18n } = useTranslation()
  const { control } = useFormContext<TournamentCreateValues>()
  const { field, fieldState } = useController({ control, name: 'restrictedWeapons' })
  const language = resolveLanguage(i18n.resolvedLanguage)
  return <Card className="border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><ShieldBan className="size-5 text-primary" />{t('createTournament.weaponRestrictions')}</CardTitle><p className="text-xs text-muted-foreground">{t(standalone ? 'casualMatches.weaponHint' : 'createTournament.weaponHint')}</p></CardHeader>
    <CardContent className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="text-sm text-muted-foreground">{t('createTournament.restrictedCount', { countText: formatNumber(field.value.length, language) })}</span>
        <div className="flex gap-2">
          {standalone && <Button type="button" variant="outline" size="sm"
            onClick={() => field.onChange(weaponCatalog.map(item => item.id))}>{t('casualMatches.banAll')}</Button>}
          <Button type="button" variant="outline" size="sm" onClick={() => field.onChange([])}>{t('createTournament.allowAll')}</Button>
        </div>
      </div>
      {weaponCategories.map(category => <div key={category} className="flex flex-col gap-2">
        <div className="flex items-center justify-between gap-2">
          <h3 className="text-xs font-medium text-muted-foreground">{t(`weapons.${category}` as const)}</h3>
          {standalone && <Button type="button" variant="outline" size="sm"
            onClick={() => field.onChange(weaponCatalog.filter(item => item.category !== category).map(item => item.id))}>
            {t('casualMatches.onlyCategory', { category: t(`weapons.${category}` as const) })}
          </Button>}
        </div>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3 xl:grid-cols-4">
          {weaponCatalog.filter(weapon => weapon.category === category).map(weapon => {
            const banned = field.value.includes(weapon.id)
            return <button key={weapon.id} type="button" aria-pressed={banned} onClick={() => field.onChange(banned ? field.value.filter(id => id !== weapon.id) : [...field.value, weapon.id])} className={cn('flex min-w-0 flex-col gap-2 rounded-lg border p-2 text-start focus-visible:ring-2 focus-visible:ring-ring', banned ? 'border-red-500/60 bg-red-500/10' : 'bg-background/30 hover:border-muted-foreground')}>
              <div className="flex h-8 items-center justify-between gap-1">{weapon.image ? <img src={weapon.image} alt="" className="h-7 w-16 object-contain brightness-0 invert" /> : <Crosshair className="size-6 text-muted-foreground" />}{banned ? <Ban className="size-4 shrink-0 text-red-400" /> : <ShieldCheck className="size-4 shrink-0 text-muted-foreground" />}</div>
              <span className="truncate text-xs font-medium">{weapon.name}</span>
              <span className={cn('text-xs', banned ? 'text-red-400' : 'text-muted-foreground')}>{t(banned ? 'createTournament.restricted' : 'createTournament.allowed')}</span>
            </button>
          })}
        </div>
      </div>)}
      <FieldError>{fieldState.error && t('validation.weapons')}</FieldError>
    </CardContent>
  </Card>
}
