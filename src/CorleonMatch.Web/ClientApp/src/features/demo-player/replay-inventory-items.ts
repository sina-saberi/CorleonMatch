import { weaponCatalog } from '@/constants/game-catalog'

export function inventorySlots(items: string[], activeWeapon: string | null) {
  const keys = items.map(item => item.toLowerCase().replace(/^weapon_/, ''))
  const active = activeWeapon?.toLowerCase().replace(/^weapon_/, '')
  const firearms = weaponCatalog.filter(weapon => keys.includes(weapon.id))
  const secondary = firearms.filter(weapon => weapon.category === 'pistols')
  const primary = firearms.filter(weapon => weapon.category !== 'pistols')
  // Transitions can briefly retain more than one gun in a slot. Prefer the
  // recorded active weapon; otherwise leave an ambiguous slot unassigned.
  const choose = (weapons: typeof firearms) => weapons.find(weapon => weapon.id === active) ?? (weapons.length === 1 ? weapons[0] : undefined)
  return {
    flashes: keys.filter(key => key === 'flashbang').length,
    smoke: keys.includes('smokegrenade'),
    he: keys.includes('hegrenade'),
    secondary: choose(secondary)?.id,
    primary: choose(primary)?.id,
    bomb: keys.includes('c4'),
  }
}

