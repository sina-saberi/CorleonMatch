import { equipmentAssets } from '@/constants/assets'
import { weaponCatalog } from '@/constants/game-catalog'

export function ReplayWeapon({ weapon, compact = false }: { weapon: string, compact?: boolean }) {
  const key = weapon.toLowerCase().replace(/^weapon_/, '')
  const entry = weaponCatalog.find(item => item.id === key)
  const equipment: Record<string, string> = { flashbang: equipmentAssets.flashbang, smokegrenade: equipmentAssets.smoke, smoke: equipmentAssets.smoke, hegrenade: equipmentAssets.he, he: equipmentAssets.he, flash: equipmentAssets.flashbang, c4: equipmentAssets.c4, knife: equipmentAssets.knife, explosion: equipmentAssets.explosion, bomb: equipmentAssets.explosion }
  const image = entry?.image ?? equipment[key]
  if (!image) return <span className="whitespace-nowrap">{weapon}</span>
  return <img src={image} alt={entry?.name ?? weapon} title={entry?.name ?? weapon}
    className={(compact ? 'h-3' : 'h-5') + ' w-auto max-w-none shrink-0 object-contain brightness-0 invert'} />
}
