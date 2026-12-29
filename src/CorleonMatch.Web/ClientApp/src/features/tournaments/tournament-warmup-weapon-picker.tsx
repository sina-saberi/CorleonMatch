import { Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { cn } from '@/lib/utils'
import { weaponCatalog, weaponCategories } from '@/constants/game-catalog'

export function TournamentWarmupWeaponPicker({ value, restrictedWeapons, onChange }: {
  value: string[]
  restrictedWeapons: string[]
  onChange: (value: string[]) => void
}) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const available = weaponCatalog.filter(weapon => !restrictedWeapons.includes(weapon.id))
  const pistols = available.filter(weapon => weapon.category === 'pistols').map(weapon => weapon.id)
  const selectedIds = value.filter(id => !restrictedWeapons.includes(id))
  return <section className="flex flex-col gap-3">
    <h3 className="font-semibold">{t('warmup.allowedWeapons')}</h3>
    <p className="text-xs text-muted-foreground">{t('warmup.weaponPickerHint')}</p>
    <div className="flex flex-wrap items-center gap-2">
      <Button type="button" size="sm" variant="outline" disabled={!pistols.length} onClick={() => onChange(pistols)}>{t('warmup.pistolsOnly')}</Button>
      <Button type="button" size="sm" variant="outline" onClick={() => onChange(available.map(weapon => weapon.id))}>{t('createTournament.allowAll')}</Button>
      <span className="ms-auto text-xs text-muted-foreground">{t('warmup.allowedCount', { countText: formatNumber(selectedIds.length, language) })}</span>
    </div>
    {weaponCategories.map(category => {
      const weapons = available.filter(weapon => weapon.category === category)
      if (!weapons.length) return null
      const allSelected = weapons.every(weapon => value.includes(weapon.id))
      return <section key={category} className="space-y-2">
        <div className="flex items-center justify-between gap-2">
          <h4 className="text-xs font-medium text-muted-foreground">{t(`weapons.${category}` as const)}</h4>
          <Button type="button" variant="ghost" size="xs" aria-pressed={allSelected} onClick={() => onChange(allSelected ? value.filter(id => !weapons.some(weapon => weapon.id === id)) : [...new Set([...value, ...weapons.map(weapon => weapon.id)])])}>{t(allSelected ? 'warmup.deselectFamily' : 'warmup.selectFamily')}</Button>
        </div>
        <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
          {weapons.map(weapon => {
            const selected = value.includes(weapon.id)
            return <button key={weapon.id} type="button" aria-pressed={selected} onClick={() => onChange(selected ? value.filter(id => id !== weapon.id) : [...value, weapon.id])} className={cn('flex min-w-0 flex-col gap-2 rounded-lg border p-2 text-start focus-visible:ring-2 focus-visible:ring-ring', selected ? 'border-primary bg-primary/10' : 'bg-background/30 hover:border-muted-foreground')}>
              <div className="flex h-8 items-center justify-between gap-1"><img src={weapon.image} alt="" className="h-7 w-16 object-contain brightness-0 invert" /><span className={cn('grid size-4 shrink-0 place-items-center rounded border', selected && 'border-primary bg-primary text-primary-foreground')}>{selected && <Check className="size-3" />}</span></div>
              <span className="truncate text-xs font-medium">{weapon.name}</span>
            </button>
          })}
        </div>
      </section>
    })}
  </section>
}
