import { mapName } from './replay'
import { assetDownloadPercent, type AssetMessage, type RequestAssets, type World } from './assets'
import { getDownloadTournamentReplayAssetUrl } from '@/api/generated/tournament-replays/tournament-replays'
import { cachedBinaryFile } from '@/lib/binary-file-cache'
import { ApiError } from '@/lib/api'

const message = (e: unknown) => e instanceof Error ? e.message : String(e)

// Request only the named, authorized GLBs needed by this tournament recording.
async function localGlb(tournamentId: string, userId: string, stem: string, onDownloadProgress: (fraction: number) => void) {
  if (!/^[\w-]+$/.test(stem)) return
  try {
    const asset = await cachedBinaryFile(getDownloadTournamentReplayAssetUrl(tournamentId, stem), { userId, onDownloadProgress })
    return await asset.arrayBuffer()
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return
    throw error
  }
}

async function load({ info, tournamentId, userId }: RequestAssets): Promise<World> {
  const teamAssets = [[2, 't'], [3, 'ct']] as const
  const slots = 2 + teamAssets.length // Map, team packs and gear.
  let completed = 0
  let lastProgress = 0
  function report(fraction: number) {
    const progress = Math.floor(assetDownloadPercent * (completed + fraction) / slots)
    if (progress <= lastProgress) return
    lastProgress = progress
    self.postMessage({ progress } satisfies AssetMessage)
  }
  async function download(stem: string) {
    const bytes = await localGlb(tournamentId, userId, stem, report)
    report(1)
    completed++
    return bytes
  }

  const name = mapName(info.map)
  const mapGlb = await download(name)
  if (!mapGlb) {
    throw new Error('Prepared map asset is unavailable: ' + name)
  }

  const teams = new Map<number, ArrayBuffer>()
  for (const [team, skin] of teamAssets) {
    const bytes = await download(skin)
    if (bytes) teams.set(team, bytes)
  }
  const gearGlb = teams.size ? await download('gear') : undefined
  if (!teams.size) report(1)
  const notes = teams.size < 2 ? ['Include t.glb and ct.glb for both team models.'] : []
  return { surfaces: [], models: new Map(), notes, mapGlb, gearGlb, teamGlbs: teams }
}

self.onmessage = async ({ data }: MessageEvent<RequestAssets>) => {
  try {
    const world = await load(data)
    const buffers = new Set<ArrayBuffer>(world.teamGlbs?.values())
    if (world.mapGlb) buffers.add(world.mapGlb)
    if (world.gearGlb) buffers.add(world.gearGlb)
    function collect(object: object) {
      for (const value of Object.values(object)) {
        if (ArrayBuffer.isView(value) && value.buffer instanceof ArrayBuffer) buffers.add(value.buffer)
      }
    }
    for (const parts of [world.surfaces, ...world.models.values()]) {
      for (const surface of parts) {
        collect(surface)
        if (surface.image) collect(surface.image)
      }
    }
    if (world.lightmap) {
      delete world.lightmap.bump
      collect(world.lightmap)
    }
    self.postMessage({ world } satisfies AssetMessage, { transfer: [...buffers] })
  } catch (error) {
    self.postMessage({ error: message(error) } satisfies AssetMessage)
  }
}
