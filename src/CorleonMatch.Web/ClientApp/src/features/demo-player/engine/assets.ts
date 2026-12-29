import type { DecodedImage, Lightmap, Mesh } from '@gmvjs/core'

export type Surface = Pick<Mesh, 'pos' | 'nor' | 'uv' | 'uv2' | 'indices' | 'alphaTest' | 'vertexAlpha'> & {
  name: string
  sky: boolean
  image?: DecodedImage
}
export interface World {
  surfaces: Surface[]
  lightmap?: Lightmap
  models: Map<number, Surface[]>
  notes: string[]
  mapGlb?: ArrayBuffer
  gearGlb?: ArrayBuffer
  teamGlbs?: Map<number, ArrayBuffer>
}
export const assetDownloadPercent = 80

export type AssetMessage = { progress: number } | { error: string } | { world: World }
export interface RequestAssets {
  tournamentId: string
  userId: string
  info: import('./replay').Match['info']
}
