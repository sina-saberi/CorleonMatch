import type { PlayerAccount } from './player-preview-store'

// TODO(BACKEND_REPORT): no career metric report is bound. Empty counters never generate player history.
export function playerReport(_player:PlayerAccount) {
  return { aim:0, firepower:0, utility:0, support:0, survival:0, clutch:0, accuracy:0, headshots:0, adr:0, opening:0, clutchRate:0, assists:0, plants:0, defuses:0, flashes:0, utilityDamage:0, trades:0, friendlyFire:0, spending:0, mvps:0, streak:0, bestKills:0, cups:0 }
}
