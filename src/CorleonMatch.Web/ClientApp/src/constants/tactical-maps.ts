import { assets } from '@/constants/assets'

export interface TacticalMapMetadata {
  id: string
  edition: string
  bspSha256: string
  image: string | null
  width: number
  height: number
  origin: { x: number; y: number }
  worldUnitsPerPixel: number
  /** Static raster rotation in degrees; Source's runtime radar rotate/zoom flags are separate. */
  rotation: number
  calibrated: boolean
  floors?: readonly { id: string; minZ: number; maxZ: number; image: string }[]
}

/** Local CS:S textures and the downloaded CS:GO Mirage port's embedded overview.
 * The BSP fingerprints identify the calibrated editions, not every map sharing a name. */
export const tacticalMaps: Readonly<Record<string, TacticalMapMetadata>> = {
  de_dust2: { id: 'de_dust2', edition: 'CS:S stock', image: assets.tacticalDust2,
    bspSha256: '3e24a3cf2954463f7b6d0ac640aee758aa9e0a6f8d0bb06dda6fa1cb9ed78359',
    width: 1024, height: 1024, origin: { x: -2440, y: 3383 }, worldUnitsPerPixel: 4.4, rotation: 0, calibrated: true },
  de_inferno: { id: 'de_inferno', edition: 'CS:S stock', image: assets.tacticalInferno,
    bspSha256: '3b4bbd9b933711a03df450a41a85b2eed1113a5f8523cd708e47e2b8957537bd',
    width: 1024, height: 1024, origin: { x: -2087, y: 3840 }, worldUnitsPerPixel: 4.8, rotation: 0, calibrated: true },
  de_mirage: { id: 'de_mirage', edition: 'CS:GO Mirage port for CS:S (de_mirage_csgo_new)', image: assets.tacticalMirage,
    bspSha256: '0003d6eaddf67dbf8873772e2ccbee7135aacbf2f04999974fbe6d8e5ac52551',
    width: 1024, height: 1024, origin: { x: -3230, y: 1713 }, worldUnitsPerPixel: 5, rotation: 0, calibrated: true },
}
