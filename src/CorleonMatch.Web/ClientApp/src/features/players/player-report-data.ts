import type { PlayerAccount } from './player-preview-store'

export function playerReport(p:PlayerAccount) {
  const scale=p.matches?Math.min(1,p.rating/2400):0
  const n=(v:number)=>Math.round(v*scale)
  return { aim:n(95), firepower:n(98), utility:n(82), support:n(77), survival:n(88), clutch:n(86), accuracy:n(38), headshots:n(67), adr:n(110), opening:n(78), clutchRate:n(62), assists:n(p.matches*5), plants:n(p.matches*2), defuses:n(p.matches), flashes:n(p.matches*4), utilityDamage:n(p.matches*120), trades:n(p.matches*3), friendlyFire:n(p.matches*4), spending:n(4200), mvps:n(p.matches*.6), streak:n(9), bestKills:p.matches?Math.ceil(p.kills/p.matches*1.8):0, cups:n(4) }
}
