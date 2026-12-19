import { registerHooks } from 'node:module'
import { readFileSync, writeFileSync } from 'node:fs'
import assert from 'node:assert/strict'
import { pathToFileURL } from 'node:url'
const root = new URL('../', import.meta.url)
const source = new URL('src/CorleonMatch.Web/ClientApp/src/', root)
registerHooks({resolve(s,c,next){
 if(s.startsWith('@/'))return next(new URL(s.slice(2)+'.ts',source).href,c)
 if(s.startsWith('.') && c.parentURL?.startsWith(source.href) && !/\.[a-z]+$/.test(s))return next(new URL(s+'.ts',c.parentURL).href,c)
 return next(s,c)
}})
const { reportMatches, rankPlayers, filterMatches, defaultFilters } = await import(new URL('features/reports/report-data.ts',source))
const { economyReport } = await import(new URL('features/reports/report-economy-data.ts',source))
const { playerSpending, playerWeaponReport } = await import(new URL('features/players/player-report-data.ts',source))
const { chemistryReport } = await import(new URL('features/reports/report-chemistry-data.ts',source))
const directory = process.argv[2] ? pathToFileURL(process.argv[2].replace(/[\\/]?$/,'/')) : new URL('artifacts/fresh-validation-20261219/campaign-audit/',root)
const rows = JSON.parse(readFileSync(new URL('history-rows.json',directory),'utf8'))
const matches = reportMatches(rows)
const close = (a,b) => assert.ok(a != null && b != null && Math.abs(a-b)<1e-10,`${a} != ${b}`)
assert.equal(matches.length,6)
assert.equal(reportMatches([...rows,...rows]).length,6)
const sum = (rs,k) => rs.reduce((v,r)=>v+Number(r[k]),0)
for(const p of rankPlayers(matches)) {
  const entries = rows.flatMap(r=>r.result.players.filter(x=>x.userId===p.player.id).map(x=>({x,a:r.result.statistics.players.find(a=>a.matchPlayerId===x.matchPlayerId),r})))
  const ps = entries.map(e=>e.x), rounds=sum(ps,'rounds'), kills=sum(ps,'kills'), deaths=sum(ps,'deaths'), assists=sum(ps,'assists'), damage=sum(ps,'effectiveEnemyDamage')
  assert.equal(p.matches,entries.length)
  for(const [k,v] of Object.entries({kills,deaths,assists,rounds}))assert.equal(p[k],v)
  close(p.kd,kills/deaths);close(p.adr,damage/rounds);close(p.accuracy,sum(ps,'hits')/sum(ps,'shots'))
  const survived=sum(entries.map(e=>e.a),'roundsSurvived')
  close(p.rating,.4*(kills/rounds)/.7+.3*(damage/rounds)/75+.2*(survived/rounds)/.35+.1*(assists/rounds)/.15)
  const spending=playerSpending(matches,p.player.id)
  close(spending.average,sum(entries.map(e=>e.a),'purchaseSpending')/rounds)
  assert.equal(spending.coveredMaps,entries.length)
  const tournaments=[...new Set(entries.map(e=>e.r.tournamentId))]
  const cups=tournaments.filter(id=>entries.some(e=>e.r.tournamentId===id && e.r.tournamentCompleted && e.r.tournamentWinner===e.x.team)).length
  assert.equal(p.cups,cups)
}
const economy=economyReport(matches)
const allAdvanced=rows.flatMap(r=>r.result.statistics.players)
assert.equal(economy.total.spending,sum(allAdvanced,'purchaseSpending'))
assert.equal(economy.totalPlayers,60);assert.equal(economy.coveredPlayers,60)
assert.equal(economy.purchaseRounds,480);assert.equal(economy.categorizedRounds,480)
assert.equal(sum(economy.categories,'spending'),economy.total.spending)
assert.equal(sum(economy.buyTypes,'rounds'),480)
for(const fa of [false,true]) {
 for(const tournament of new Set(rows.map(r=>r.tournamentId))) {
  assert.equal(filterMatches(matches,{...defaultFilters,period:'allTime',tournament},fa).length,2)
 }
 for(const map of new Set(matches.map(m=>m.map))) {
  assert.equal(filterMatches(matches,{...defaultFilters,period:'allTime',map},fa).length,matches.filter(m=>m.map===map).length)
 }
 for(const side of ['ct','t']) {
  const filtered=filterMatches(matches,{...defaultFilters,period:'allTime',side},fa)
  for(const match of filtered) for(const entry of match.players) {
   const raw=rows.find(r=>r.result.mapMatchId===match.id).result.players.find(p=>p.userId===entry.player.id)
   const expected=raw.combatBreakdown.sides.find(s=>s.side===side)
   for(const k of ['kills','deaths','headshots','rounds'])assert.equal(entry[k],expected[k])
  }
 }
}
const weapons=playerWeaponReport(matches)
assert.equal(sum(weapons,'kills'),sum(rows.flatMap(r=>r.result.players),'kills'))
assert.equal(sum(weapons,'shots'),sum(rows.flatMap(r=>r.result.players),'shots'))
assert.equal(sum(weapons,'hits'),sum(rows.flatMap(r=>r.result.players),'hits'))
const dashboard=JSON.parse(readFileSync(new URL('dashboard.json',directory),'utf8'))
const chemistry=chemistryReport(matches)
assert.equal(chemistry.teams.length,12)
assert.equal(chemistry.pairs.reduce((n,p)=>n+p.together,0),120)
for(const pair of chemistry.pairs) {
 const together=rows.filter(r=>{
  const first=r.result.players.find(p=>p.userId===pair.first.id),second=r.result.players.find(p=>p.userId===pair.second.id)
  return first && second && first.team===second.team
 })
 assert.equal(pair.together,together.length)
 const wins=together.filter(r=>{
  const team=r.result.players.find(p=>p.userId===pair.first.id).team
  return team==='Alpha'?r.result.alphaScore>r.result.bravoScore:r.result.bravoScore>r.result.alphaScore
 }).length
 assert.equal(pair.pairWins,wins);close(pair.pairWinRate,wins/together.length)
 const ps=together.flatMap(r=>r.result.players.filter(p=>[pair.first.id,pair.second.id].includes(p.userId)))
 close(pair.combinedKd,sum(ps,'kills')/sum(ps,'deaths'))
}
assert.equal(dashboard.activeTournaments,0)
for(const recent of dashboard.recentMatches) {
 const match=rows.find(r=>r.result.tournamentMapId===recent.tournamentMapId).result
 assert.equal(recent.alpha,match.alphaScore);assert.equal(recent.bravo,match.bravoScore)
 assert.equal(recent.playerTeam,match.players.find(p=>p.userId==='7e4f52ec-a709-453d-a46b-30ca6d622df6').team)
}
const result={status:'PASS',maps:6,playerMapRows:60,players:rankPlayers(matches).length,purchaseRounds:480,spending:economy.total.spending,chemistryPairs:chemistry.pairs.length,checks:'History deduplication, career inputs and rational rating, profile spending, cups, map/weapon totals, tournament/map/side filters in both languages, economy coverage/categories, chemistry actual teammate pairs/wins/KD, dashboard scores and actual owner team. Browser interaction not covered.'}
writeFileSync(new URL('cross-report-audit.json',directory),JSON.stringify(result,null,2))
console.log(JSON.stringify(result,null,2))
