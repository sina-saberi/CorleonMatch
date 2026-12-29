import { parseDemo, readDemoInfo } from '@gdrjs/core'
import { createCssReplayEngine } from './css-engine'
import { indexMotion, visible, type Match, type ParseMessage, type ViewSample, type BombPosition, type BombTimerSample, type VisualBurst, type BloodHit, type DefuseAction } from './replay'

function send(message: ParseMessage, buffers: ArrayBuffer[] = []) {
  self.postMessage(message, { transfer: buffers })
}

self.onmessage = async ({ data: file }: MessageEvent<File>) => {
  try {
    const bytes = new Uint8Array(await file.arrayBuffer())
    const views: ViewSample[][] = []
    const bombs: BombPosition[] = []
    const defuses: DefuseAction[] = []
    const bombTimers: BombTimerSample[] = []
    const bursts: VisualBurst[] = []
    const bloodHits: BloodHit[] = []
    const cssReplayEngine = createCssReplayEngine(views, bombs, bursts, bloodHits, defuses, bombTimers)
    const header = readDemoInfo(bytes, [cssReplayEngine])
    if (header.game !== 'css') throw new Error('Expected a Counter-Strike: Source recording (cstrike).')
    let last = 0
    const { info, players, frames, tracks, strings, rounds, events, warnings, teamNames, inventory, grenades } = parseDemo(bytes, [cssReplayEngine], {
      sampleRate: 16,
      onProgress(done, total) {
        const progress = Math.min(99, Math.floor(done * 100 / total))
        if (progress > last) send({ progress })
        last = progress
      },
    })
    if (!frames.count) throw new Error('No frames decoded. The demo may be incomplete or use an unsupported protocol.')
    if (!tracks.some(p => p.flags.some((_, i) => visible(p, i)))) {
      warnings.push('No living player positions decoded. Only free flight is available.')
    }
    if (!events.some(e => e.type === 'shot' && e.player !== undefined)) {
      warnings.push('No player-linked shot events decoded. Firing effects are unavailable.')
    }
    if (!tracks.some(p => p.weapon.some(index => index > 0))) {
      warnings.push('No active item tracks decoded. Only explicit event items can be shown.')
    }
    const match: Match = {
      info, players, frames, tracks, rounds, warnings, strings, teamNames, inventory, grenades, views, bombs, bursts, defuses, bombTimers,
      bloodHits: bloodHits.sort((a, b) => a.t - b.t),
      motion: indexMotion(frames, tracks, events),
      events: events.filter(e => ['kill', 'hurt', 'bomb', 'grenade', 'blind', 'round_start', 'freeze_end', 'round_end'].includes(e.type))
        .sort((a, b) => a.t - b.t || a.tick - b.tick),
    }
    const buffers = new Set<ArrayBuffer>()
    for (const group of [frames, ...tracks, ...match.motion, ...match.motion.flatMap(m => m.eye ? [m.eye] : []), ...grenades]) {
      for (const value of Object.values(group)) {
        if (ArrayBuffer.isView(value) && value.buffer instanceof ArrayBuffer) buffers.add(value.buffer)
      }
    }
    send({ match }, [...buffers])
  } catch (error) {
    send({ error: error instanceof Error ? error.message : String(error) })
  }
}
