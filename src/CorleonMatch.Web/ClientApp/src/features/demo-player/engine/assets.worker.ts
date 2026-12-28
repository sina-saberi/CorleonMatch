import { mapName } from './replay'
import type { AssetMessage, RequestAssets, World } from './assets'
import { downloadTournamentReplayAsset } from '@/api/generated/tournament-replays/tournament-replays'
import { ApiError } from '@/lib/api'

const status = (status: string) => self.postMessage({ status } satisfies AssetMessage)
const message = (e: unknown) => e instanceof Error ? e.message : String(e)

// Request only the named, authorized GLBs needed by this tournament recording.
async function localGlb(tournamentId: string, stem: string) {
  if (!/^[\w-]+$/.test(stem)) return
  try { return await (await downloadTournamentReplayAsset(tournamentId, stem)).arrayBuffer() }
  catch (error) {
    if (error instanceof ApiError && error.status === 404) return
    throw error
  }
}

async function load({ info, tournamentId }: RequestAssets): Promise<World> {
  const name = mapName(info.map)
  status('Loading ' + name + '.glb')
  const mapGlb = await localGlb(tournamentId, name)
  if (!mapGlb) {
    throw new Error('Prepared map asset is unavailable: ' + name)
  }

  const teams = new Map<number, ArrayBuffer>()
  for (const [team, skin] of [[2, 't'], [3, 'ct']] as const) {
    const bytes = await localGlb(tournamentId, skin)
    if (bytes) teams.set(team, bytes)
  }
  const gearGlb = teams.size ? await localGlb(tournamentId, 'gear') : undefined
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
