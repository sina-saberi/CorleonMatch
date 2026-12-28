import type { Pose } from './replay'

// Own only the pending handoff; playback revisions explicitly reset it on seeks.
export class AutoSpectator {
  private selected = -1
  private revision = -1
  private selectionRevision = -1
  private since?: number
  private team?: number

  update(poses: ReadonlyMap<number, Pose>, selected: number, time: number, enabled: boolean, revision: number, selectionRevision: number) {
    const reset = selected !== this.selected || revision !== this.revision || selectionRevision !== this.selectionRevision
    if (reset) {
      this.since = undefined
      this.team = poses.get(selected)?.team
      this.selected = selected
      this.revision = revision
      this.selectionRevision = selectionRevision
    }
    const pose = poses.get(selected)
    if (pose) this.team = pose.team
    const alive = (p: Pose | undefined) => p !== undefined && p.death === undefined && p.hp > 0
    if (!enabled || selected < 0 || alive(pose)) { this.since = undefined; return selected }
    this.since ??= reset ? time : time - (pose?.death ?? 0)
    if (time - this.since < 5) return selected
    const living = [...poses].filter(([, p]) => alive(p)).sort(([a, pa], [b, pb]) =>
      Number(pb.team === this.team) - Number(pa.team === this.team) || a - b)
    return living[0]?.[0] ?? selected
  }
}
