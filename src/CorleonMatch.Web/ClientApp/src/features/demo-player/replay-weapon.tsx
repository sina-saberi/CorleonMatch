import { weaponCatalog } from '@/constants/game-catalog'

export function ReplayWeapon({ weapon }: { weapon: string }) {
  const key = weapon.toLowerCase().replace(/^weapon_/, '')
  const entry = weaponCatalog.find(item => item.id === key)
  if (!entry) return <span className="whitespace-nowrap">{weapon}</span>
  return <img src={entry.image} alt={entry.name} title={entry.name}
    className="h-5 w-auto max-w-none shrink-0 object-contain brightness-0 invert" />
}
