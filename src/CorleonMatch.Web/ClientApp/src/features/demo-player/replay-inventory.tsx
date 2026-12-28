import { equipmentAssets } from '@/constants/assets'
import { useTranslation } from 'react-i18next'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { ReplayWeapon } from './replay-weapon'
import { inventorySlots } from './replay-inventory-items'

export function ReplayInventory({ items, activeWeapon }: { items: string[] | null, activeWeapon: string | null }) {
  const { t, i18n } = useTranslation()
  const slots = items ? inventorySlots(items, activeWeapon) : null
  const count = slots ? formatNumber(slots.flashes, resolveLanguage(i18n.resolvedLanguage)) : ''
  return <span role="group" aria-label={t('demoPlayer.inventory')}
    className="flex min-h-7 w-full flex-wrap items-center justify-end gap-2 rounded-md border bg-background/40 px-2 py-1 text-muted-foreground">
    {!slots ? <span className="sr-only">{t('demoPlayer.inventoryUnavailable')}</span> : <>
      {slots.flashes > 0 && <span role="img" title={t('demoPlayer.flashbangCount', { value: count })}
        aria-label={t('demoPlayer.flashbangCount', { value: count })} className="relative inline-flex size-5 shrink-0 items-center justify-center">
        {slots.flashes > 1 && <img src={equipmentAssets.flashbang} alt="" className="absolute -start-0.5 -top-0.5 size-4 object-contain brightness-0 invert opacity-40" />}
        <img src={equipmentAssets.flashbang} alt="" className="relative size-4 object-contain brightness-0 invert" />
        {slots.flashes > 1 && <span aria-hidden="true" className="absolute -bottom-0.5 -end-1 rounded-sm bg-card px-0.5 text-xs leading-none text-foreground">{count}</span>}
      </span>}
      {slots.smoke && <span role="img" title={t('demoPlayer.grenades.smoke')} aria-label={t('demoPlayer.grenades.smoke')}><img src={equipmentAssets.smoke} alt="" className="size-4 object-contain brightness-0 invert" /></span>}
      {slots.he && <span role="img" title={t('demoPlayer.grenades.he')} aria-label={t('demoPlayer.grenades.he')}><img src={equipmentAssets.he} alt="" className="size-4 object-contain brightness-0 invert" /></span>}
      {slots.secondary && <ReplayWeapon weapon={slots.secondary} compact />}
      {slots.primary && <ReplayWeapon weapon={slots.primary} compact />}
      {slots.bomb && <span role="img" title={t('demoPlayer.carriedBomb')} aria-label={t('demoPlayer.carriedBomb')}><img src={equipmentAssets.c4} alt="" className="size-4 object-contain brightness-0 invert" /></span>}
    </>}
  </span>
}
