import type { Match } from './replay'

export class Playback {
  revision = 0
  selectionRevision = 0
  time = 0
  speed = 1
  playing = false
  readonly duration: number

  constructor(match: Match) {
    this.duration = match.frames.time[match.frames.count - 1]
  }

  seek(time: number) {
    this.revision++
    this.setTime(time)
  }

  private setTime(time: number) {
    this.time = Math.max(0, Math.min(time, this.duration))
    if (this.time === this.duration) this.playing = false
  }

  selectPlayer() { this.selectionRevision++ }

  toggle() {
    if (!this.playing && this.time >= this.duration) this.seek(0)
    this.playing = !this.playing
  }

  setSpeed(speed: number) {
    if ([0.25, 0.5, 1, 1.5, 2, 4].includes(speed)) this.speed = speed
  }

  advance(seconds: number) {
    if (this.playing) this.setTime(this.time + seconds * this.speed)
  }
}

export function clock(seconds: number) {
  const whole = Math.floor(seconds)
  return [Math.floor(whole / 60), whole % 60].map(n => String(n).padStart(2, '0')).join(':')
}
