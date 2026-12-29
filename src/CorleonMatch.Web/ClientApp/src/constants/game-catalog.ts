import { mapAssets, weaponAssets } from '@/constants/assets'

export const mapCatalog: { id: string; name: string; image?: string; custom: boolean; warmupOnly?: boolean }[] = [
  { id: 'de_dust2', name: 'Dust2', image: mapAssets.dust2, custom: false },
  { id: 'de_inferno', image: mapAssets.inferno, name: 'Inferno', custom: false },
  { id: 'de_mirage', name: 'Mirage', image: mapAssets.mirage, custom: true },
  { id: 'de_nuke', image: mapAssets.nuke, name: 'Nuke', custom: false },
  { id: 'de_train', image: mapAssets.train, name: 'Train', custom: false },
  { id: 'de_aztec', image: mapAssets.aztec, name: 'Aztec', custom: false },
  { id: 'de_cache', image: mapAssets.cache, name: 'Cache', custom: true },
  { id: 'de_overpass', image: mapAssets.overpass, name: 'Overpass', custom: true },
  { id: 'aim_warmup', name: 'Aim Warmup', custom: true, warmupOnly: true },
]

export const weaponCategories = ['pistols', 'rifles', 'snipers', 'smgs', 'shotguns', 'machineGuns'] as const
export const defaultRestrictedWeapons = ['g3sg1', 'sg550'] as const
export const weaponCatalog: { id: string; name: string; category: typeof weaponCategories[number]; image: string }[] = [
  { id: 'glock', name: 'Glock', category: 'pistols', image: weaponAssets.glock },
  { id: 'usp', name: 'USP', category: 'pistols', image: weaponAssets.usp },
  { id: 'p228', name: 'P228', category: 'pistols', image: weaponAssets.p228 },
  { id: 'deagle', name: 'Desert Eagle', category: 'pistols', image: weaponAssets.deagle },
  { id: 'elite', name: 'Dual Elites', category: 'pistols', image: weaponAssets.elite },
  { id: 'fiveseven', name: 'Five-SeveN', category: 'pistols', image: weaponAssets.fiveseven },
  { id: 'ak47', name: 'AK-47', category: 'rifles', image: weaponAssets.ak47 },
  { id: 'm4a1', name: 'M4A1', category: 'rifles', image: weaponAssets.m4a1 },
  { id: 'galil', name: 'Galil', category: 'rifles', image: weaponAssets.galil },
  { id: 'famas', name: 'FAMAS', category: 'rifles', image: weaponAssets.famas },
  { id: 'aug', name: 'AUG', category: 'rifles', image: weaponAssets.aug },
  { id: 'sg552', name: 'SG552', category: 'rifles', image: weaponAssets.sg552 },
  { id: 'awp', name: 'AWP', category: 'snipers', image: weaponAssets.awp },
  { id: 'scout', name: 'Scout', category: 'snipers', image: weaponAssets.scout },
  { id: 'g3sg1', name: 'G3SG1', category: 'snipers', image: weaponAssets.g3sg1 },
  { id: 'sg550', name: 'SG550', category: 'snipers', image: weaponAssets.sg550 },
  { id: 'mac10', name: 'MAC-10', category: 'smgs', image: weaponAssets.mac10 },
  { id: 'tmp', name: 'TMP', category: 'smgs', image: weaponAssets.tmp },
  { id: 'mp5navy', name: 'MP5', category: 'smgs', image: weaponAssets.mp5navy },
  { id: 'ump45', name: 'UMP-45', category: 'smgs', image: weaponAssets.ump45 },
  { id: 'p90', name: 'P90', category: 'smgs', image: weaponAssets.p90 },
  { id: 'm3', name: 'M3', category: 'shotguns', image: weaponAssets.m3 },
  { id: 'xm1014', name: 'XM1014', category: 'shotguns', image: weaponAssets.xm1014 },
  { id: 'm249', name: 'M249', category: 'machineGuns', image: weaponAssets.m249 },
]
