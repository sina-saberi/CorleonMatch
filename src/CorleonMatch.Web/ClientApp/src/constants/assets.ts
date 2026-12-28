import domination from '@/assets/killfeed/domination.png'
import headshot from '@/assets/killfeed/headshot.png'
import noScope from '@/assets/killfeed/no-scope.png'
import revenge from '@/assets/killfeed/revenge.png'
import suicide from '@/assets/killfeed/suicide.png'
import throughSmoke from '@/assets/killfeed/through-smoke.png'
import wallbang from '@/assets/killfeed/wallbang.png'
import whileFlashed from '@/assets/killfeed/while-flashed.png'
import ak47 from '@/assets/weapons/ak47.svg'
import flashbang from '@/assets/equipment/flashbang-killfeed.png'
import smoke from '@/assets/equipment/smoke-grenade-killfeed.png'
import he from '@/assets/equipment/high-explosive-grenade-killfeed.png'
import c4 from '@/assets/equipment/c4-explosive-killfeed.png'

import knife from '@/assets/equipment/m9-bayonet-killfeed.png'
import explosion from '@/assets/equipment/bomb-explosion-killfeed.png'
import emptyGlock from '@/assets/illustrations/empty-glock.svg'
import m4a1 from '@/assets/weapons/m4a1.svg'
import awp from '@/assets/weapons/awp.svg'
import deagle from '@/assets/weapons/deagle.svg'
import usp from '@/assets/weapons/usp_silencer.svg'

import glock from '@/assets/weapons/glock.svg'
import p228 from '@/assets/weapons/p250.svg'
import elite from '@/assets/weapons/elite.svg'
import fiveseven from '@/assets/weapons/fiveseven.svg'
import galil from '@/assets/weapons/galilar.svg'
import famas from '@/assets/weapons/famas.svg'
import aug from '@/assets/weapons/aug.svg'
import sg552 from '@/assets/weapons/sg556.svg'
import scout from '@/assets/weapons/ssg08.svg'
import g3sg1 from '@/assets/weapons/g3sg1.svg'
import sg550 from '@/assets/weapons/scar20.svg'
import mac10 from '@/assets/weapons/mac10.svg'
import tmp from '@/assets/weapons/mp9.svg'
import mp5navy from '@/assets/weapons/mp5sd.svg'
import ump45 from '@/assets/weapons/ump45.svg'
import p90 from '@/assets/weapons/p90.svg'
import m3 from '@/assets/weapons/nova.svg'
import xm1014 from '@/assets/weapons/xm1014.svg'
import m249 from '@/assets/weapons/m249.svg'

export const killfeedAssets = { domination, headshot, noScope, revenge, suicide, throughSmoke, wallbang, whileFlashed } as const

export const equipmentAssets = { flashbang, smoke, he, c4, knife, explosion } as const

export const weaponAssets = { ak47, m4a1, awp, deagle, usp, glock, p228, elite, fiveseven, galil, famas, aug, sg552, scout, g3sg1, sg550, mac10, tmp, mp5navy, ump45, p90, m3, xm1014, m249 } as const

export const assets = {
  emptyGlock,
  tacticalDust2: '/tactical-maps/de_dust2.png',
  tacticalInferno: '/tactical-maps/de_inferno.png',
  tacticalMirage: '/tactical-maps/de_mirage.png',
  logo: '/corleon-match-logo.png',
  dashboardBannerBackground: '/banner3.png',
  dashboardBannerSoldiers: '/banner2.png',
  dashboardBannerEffect: '/banner1.png',
  tournamentBackground: '/Desert Strike_ Tactical Gatefront-6.png',
  tournamentMirage: '/Tactical Strike at Mirage A Site-7.png',
  sidebarBackground: '/Dusty A-Site Crates and Orange Smoke-5.png',
} as const

export const mapAssets = {
  dust2: '/maps/dust2.jpg',
  inferno: '/maps/de_inferno.webp',
  mirage: '/maps/de_mirage.webp',
  nuke: '/maps/de_nuke.webp',
  train: '/maps/de_train.webp',
  aztec: '/maps/de_aztec.webp',
  cache: '/maps/de_cache.webp',
  overpass: '/maps/de_overpass.webp',
} as const
