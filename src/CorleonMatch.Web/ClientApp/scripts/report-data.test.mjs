import { registerHooks } from 'node:module'
import { test } from 'node:test'
import assert from 'node:assert/strict'

// Node's built-in TypeScript support exercises the source directly, without
// adding a test framework or changing the application's Vite alias.
registerHooks({
  resolve(specifier, context, next) {
    return next(specifier.startsWith('@/') ? new URL('../src/'+specifier.slice(2)+'.ts', import.meta.url).href : specifier, context)
  },
})
const { reportMatches, rankPlayers, filterMatches, defaultFilters, compareMetric } = await import('../src/features/reports/report-data.ts')
const { withinReportPeriod } = await import('../src/lib/date-time.ts')
const { playerSpending, playerWeaponReport } = await import('../src/features/players/player-report-data.ts')
const { economyReport } = await import('../src/features/reports/report-economy-data.ts')
const { comparisonAccuracy } = await import('../src/features/reports/report-comparison-data.ts')

function capture(id='map-one', overrides={}) {
  return { tournamentId:'tournament',tournamentName:'Cup',evidenceReceivedDate:'2026-12-10',evidenceReceivedTime:'12:00:00',
    result:{mapMatchId:id,name:'de_dust2',alphaScore:0,bravoScore:4,players:[{
      userId:'bravo',name:'Bravo player',team:'Bravo',kills:'3',deaths:1,combatBreakdown:null,...overrides,
    }]},
  }
}

test('frozen Bravo membership determines wins and repeated map identity is counted once',()=>{
  const rows=reportMatches([capture(),capture()])
  const player=rankPlayers(rows)[0]
  assert.equal(rows.length,1)
  assert.equal(player.matches,1)
  assert.equal(player.wins,1)
  assert.equal(player.kills,3)
  assert.equal(player.rating,null)
})

test('a verified zero-round absence does not count as a played map', () => {
  const rows = reportMatches([capture('played', { rounds: 4 }), capture('absent', { rounds: 0, kills: 0, deaths: 0 })])
  const player = rankPlayers(rows)[0]
  assert.equal(player.matches, 1)
  assert.equal(player.kills, 3)
})

test('an unavailable map preserves verified career totals while observed zero remains zero',()=>{
  const rows=reportMatches([capture(),capture('map-two',{kills:null,deaths:null})])
  const player=rankPlayers(rows)[0]
  assert.equal(player.kills,3)
  assert.equal(player.deaths,1)
  assert.equal(player.kd,3)
  assert.equal(player.killsMaps,1)
  assert.equal(player.rank,null)
  const zero=rankPlayers(reportMatches([capture('zero',{kills:0,deaths:0})]))[0]
  assert.equal(zero.kills,0)
  assert.equal(zero.kd,null)
})

test('side filters use round slices through halftime and never assign a whole map to one side',()=>{
  const breakdown={weapons:[{weapon:'ak47',kills:3,headshots:1}],sides:[
    {side:'t',rounds:2,kills:1,deaths:0,headshots:0,weapons:[{weapon:'ak47',kills:1,headshots:0}]},
    {side:'ct',rounds:2,kills:2,deaths:1,headshots:1,weapons:[{weapon:'ak47',kills:2,headshots:1}]},
  ]}
  const matches=reportMatches([capture('known',{combatBreakdown:breakdown}),capture('old')])
  const filtered=filterMatches(matches,{...defaultFilters,period:'allTime',side:'ct'},false)
  assert.equal(filtered.find(m=>m.id==='known').players[0].kills,2)
  assert.equal(filtered.find(m=>m.id==='known').players[0].weapons[0].kills,2)
  assert.equal(filtered.find(m=>m.id==='old').players[0].kills,null)
  assert.equal(matches.find(m=>m.id==='known').players[0].kills,3)
})

test('undated maps remain in all-time and custom dates remain Gregorian in both UI languages',()=>{
  assert.equal(withinReportPeriod('', 'allTime','','','en'),true)
  assert.equal(withinReportPeriod('', 'thisMonth','','','en'),false)
  for(const language of ['en','fa']) {
    assert.equal(withinReportPeriod('2026-12-10T12:00:00Z','custom','2026-12-10','2026-12-10',language),true)
    assert.equal(withinReportPeriod('2026-12-10T12:00:00Z','custom','2026-12-11','2026-12-12',language),false)
  }
})

test('unknown metrics sort last in either direction',()=>{
  assert.equal(compareMetric(null,0,true),1)
  assert.equal(compareMetric(null,0,false),1)
  assert.equal(compareMetric(0,null,false),-1)
})

function ratedCapture(id,rounds,rating,kills,damage,assists,shots,hits) {
  const row=capture(id,{matchPlayerId:'frozen-player',rounds,kills,assists,headshots:1,effectiveEnemyDamage:damage,shots,hits,
    combatBreakdown:{weapons:[{weapon:'ak47',kills,headshots:1}],sides:[]}})
  row.tournamentCompleted=true
  row.tournamentWinner='Bravo'
  row.result.statistics={formulaVersion:'corleon-rating-v1',accuracyStatus:'Complete',orderedCombatComplete:true,plantsComplete:true,
    players:[{matchPlayerId:'frozen-player',formulaVersion:'corleon-rating-v1',rating,roundsSurvived:rounds-1,longestStreak:kills,enemyHeDamage:20}],
    clutches:[{matchPlayerId:'frozen-player',outcome:'Won'}],plants:[],utility:[]}
  return row
}

test('career rating uses eligible-round weights and career totals use all completed maps once',()=>{
  const first=ratedCapture('map-one',4,1.5,4,300,1,20,10)
  const second=ratedCapture('map-two',8,0.75,8,400,2,40,12)
  const maps=reportMatches([first,second,second])
  const player=rankPlayers(maps)[0]
  assert.equal(player.rating,1)
  assert.equal(player.change,-0.75)
  assert.equal(player.matches,2)
  assert.equal(player.assists,3)
  assert.equal(player.adr,700/12)
  assert.equal(player.accuracy,22/60)
  assert.equal(player.clutchWins,2)
  assert.equal(player.clutchRate,1)
  assert.equal(player.streak,8)
  assert.equal(player.mvps,2)
  assert.equal(player.cups,1)
  assert.equal(playerWeaponReport(maps)[0].kills,12)
  const unavailable=ratedCapture('map-three',4,null,0,0,0,0,0)
  assert.equal(rankPlayers(reportMatches([first,unavailable]))[0].rating,1.5)
})

test('weapon accuracy and efficiency use the same verified player-map records',()=>{
  const first=ratedCapture('map-one',4,1,4,300,1,20,10)
  const second=ratedCapture('map-two',8,1,8,400,2,40,12)
  first.result.statistics.players[0].weaponAccuracy=[{weapon:'ak47',side:'ct',shots:12,hits:6},{weapon:'ak47',side:'t',shots:8,hits:4}]
  const weapon=playerWeaponReport(reportMatches([first,second]))[0]
  assert.equal(weapon.kills,12)
  assert.equal(weapon.shots,20)
  assert.equal(weapon.hits,10)
  assert.equal(weapon.accuracy,0.5)
  assert.equal(weapon.killsPer100Shots,20)
  assert.equal(weapon.covered,1)
  assert.equal(weapon.total,2)
})

test('economy uses actual round debits and preserves missing item coverage',()=>{
  const row=ratedCapture('rounds',4,1,4,300,1,20,10)
  Object.assign(row.result.statistics.players[0],{purchaseSpending:6200,roundPurchases:[
    {roundSequence:1,side:'ct',spending:0,won:true,categories:[]},
    {roundSequence:2,side:'ct',spending:200,won:false,categories:[{category:'grenades',spending:200}]},
    {roundSequence:3,side:'t',spending:2000,won:false,categories:null},
    {roundSequence:4,side:'t',spending:4000,won:true,categories:[{category:'primary',spending:4000}]},
  ]})
  const report=economyReport(reportMatches([row]))
  assert.equal(report.purchaseRounds,4)
  assert.equal(report.categorizedRounds,3)
  assert.deepEqual(report.buyTypes.map(type=>type.winRate),[0.5,0,1])
  assert.equal(report.categories.find(category=>category.category==='grenades').spending,200)
})

test('side-filtered reports never reuse whole-map ratings or accuracy',()=>{
  const row=ratedCapture('map-one',4,1.5,4,300,1,20,10)
  row.result.players[0].combatBreakdown.sides=[{side:'ct',rounds:2,kills:2,deaths:0,headshots:1,weapons:[]}]
  const matches=filterMatches(reportMatches([row]),{...defaultFilters,period:'allTime',side:'ct'},false)
  const player=rankPlayers(matches)[0]
  assert.equal(player.rating,null)
  assert.equal(player.accuracy,null)
  assert.equal(player.rounds,2)
  assert.equal(player.kills,2)
})

test('opening duel rate uses total attempts and preserves unknown and zero evidence',()=>{
  const first=ratedCapture('opening-one',4,1,4,300,1,20,10)
  const second=ratedCapture('opening-two',8,1,8,400,2,40,12)
  Object.assign(first.result.statistics.players[0],{openingKills:1,openingDeaths:0})
  Object.assign(second.result.statistics.players[0],{openingKills:'1',openingDeaths:'3'})
  const career=()=>rankPlayers(reportMatches([first,second]))[0]
  assert.equal(career().opening,2/5)
  assert.equal(career().openingKills,2)
  assert.equal(career().openingDeaths,3)
  delete second.result.statistics.players[0].openingDeaths
  assert.equal(career().opening,1)
  Object.assign(first.result.statistics.players[0],{openingKills:0,openingDeaths:0})
  assert.equal(rankPlayers(reportMatches([first]))[0].opening,null)
  first.result.statistics.players[0].openingDeaths=1
  assert.equal(rankPlayers(reportMatches([first]))[0].opening,0)
})

test('new profile counts preserve observed zeros and do not infer missing map totals',()=>{
  const first=ratedCapture('profile-one',4,1,4,300,1,20,10)
  const second=ratedCapture('profile-two',8,1,8,400,2,40,12)
  Object.assign(first.result.statistics.players[0],{bombDefuses:1,friendlyFireDamage:7,tradeKills:0,flashThrows:0})
  Object.assign(second.result.statistics.players[0],{bombDefuses:0,friendlyFireDamage:5,tradeKills:2})
  const ranking=rankPlayers(reportMatches([first,second]))[0]
  assert.equal(ranking.bombDefuses,1)
  assert.equal(ranking.friendlyFireDamage,12)
  assert.equal(ranking.tradeKills,2)
  assert.equal(ranking.flashThrows,0)
  assert.equal(rankPlayers(reportMatches([first]))[0].flashThrows,0)
})

test('spending divides proven debits by all covered rounds, including zero-spend rounds',()=>{
  const paid=ratedCapture('paid-map',4,1,4,300,1,20,10)
  const noSpend=ratedCapture('zero-map',8,1,8,400,2,40,12)
  const unknown=ratedCapture('unknown-map',20,1,8,400,2,40,12)
  paid.result.statistics.players[0].purchaseSpending=600
  noSpend.result.statistics.players[0].purchaseSpending=0
  const playerId=paid.result.players[0].userId
  assert.deepEqual(playerSpending(reportMatches([paid,noSpend,unknown]),playerId),{average:50,coveredMaps:2})
  assert.deepEqual(playerSpending(reportMatches([noSpend]),playerId),{average:0,coveredMaps:1})
  assert.deepEqual(playerSpending(reportMatches([unknown]),playerId),{average:null,coveredMaps:0})
})

test('economy aggregates only covered rounds and kills and retains recorded zero spending',()=>{
  const paid=ratedCapture('paid-map',4,1,4,300,1,20,10)
  const noSpend=ratedCapture('zero-map',8,1,8,400,2,40,12)
  const unknown=ratedCapture('unknown-map',20,1,8,400,2,40,12)
  paid.result.statistics.players[0].purchaseSpending=600
  noSpend.result.statistics.players[0].purchaseSpending=0
  const matches=reportMatches([paid,noSpend,unknown])
  const report=economyReport(matches)
  assert.deepEqual(report.total,{spending:600,rounds:12,kills:12,averagePurchase:50,costPerKill:50})
  assert.deepEqual(report.players[0].rounds,12)
  assert.deepEqual(report.matches.map(map=>[map.id,map.spending]),[['paid-map',600],['zero-map',0]])
  assert.equal(report.coveredPlayers,2)
  assert.equal(report.totalPlayers,3)
  assert.equal(economyReport(reportMatches([unknown])).total.spending,null)
  assert.equal(economyReport(filterMatches(matches,{...defaultFilters,period:'allTime',side:'ct'},false)).matches.length,0)
  paid.result.players[0].kills=null
  assert.equal(economyReport(reportMatches([paid])).total.costPerKill,null)
})

test('comparison accuracy is weighted by verified shots and shows how many maps contributed',()=>{
  const mirage=ratedCapture('mirage',4,1,4,300,1,53,7)
  const nuke=ratedCapture('nuke',8,1,8,400,2,64,29)
  const dust=ratedCapture('dust',4,1,4,300,1,10,5)
  dust.result.statistics.accuracyStatus='IncompleteEvidence'
  const playerId=mirage.result.players[0].userId
  assert.deepEqual(comparisonAccuracy(reportMatches([mirage,nuke,dust]),playerId),{value:36/117,coveredMaps:2})
  const noShots=ratedCapture('no-shots',4,1,4,300,1,0,0)
  noShots.result.statistics.accuracyStatus='NoShots'
  assert.deepEqual(comparisonAccuracy(reportMatches([noShots]),playerId),{value:null,coveredMaps:1})
  assert.deepEqual(comparisonAccuracy(reportMatches([dust]),playerId),{value:null,coveredMaps:0})
})

const { balanceTeams, ratingsForBalance } = await import('../src/features/tournaments/tournament-team-balance.ts')
test('unrated players use the roster average, population average, or neutral rating', () => {
  const recorded = new Map([['a', 2], ['b', 1], ['outside', 3]])
  const partial = ratingsForBalance(['a','b','new'], recorded)
  assert.deepEqual([...partial.ratings.values()], [2, 1, 1.5])
  assert.equal(partial.estimated, true)
  assert.equal(recorded.has('new'), false)
  assert.deepEqual([...ratingsForBalance(['new'], recorded).ratings.values()], [2])
  assert.deepEqual([...ratingsForBalance(['new','other'], new Map()).ratings.values()], [1,1])
  assert.equal(ratingsForBalance(['a','b'], recorded).estimated, false)
})
test('rating balance minimizes the equal-size gap and preserves identities through 32 slots',()=>{
  const ratings=new Map([['a',10],['b',9],['c',2],['d',1]])
  const balanced=balanceTeams([...ratings.keys()],ratings)
  const totals=balanced.map(team=>team.reduce((sum,id)=>sum+ratings.get(id),0))
  assert.deepEqual(totals,[11,11])
  assert.deepEqual(balanced.flat().sort(),[...ratings.keys()])
  assert.throws(()=>balanceTeams(['a','missing'],ratings))
  const many=new Map(Array.from({length:32},(_,i)=>['player-'+i,1]))
  const full=balanceTeams([...many.keys()],many)
  assert.deepEqual(full.map(team=>team.length),[16,16])
  assert.equal(new Set(full.flat()).size,32)
})

test('average kills per played map respects filters, missing evidence and zero',()=>{
  const maps=reportMatches([capture('one',{kills:3}),capture('two',{kills:8}),capture('two',{kills:8}),capture('absent',{rounds:0,kills:0})])
  assert.equal(rankPlayers(maps)[0].averageKills,5.5)
  assert.equal(rankPlayers(maps.filter(m=>m.id==='one'))[0].averageKills,3)
  assert.equal(rankPlayers(reportMatches([capture('zero',{kills:0})]))[0].averageKills,0)
  assert.equal(rankPlayers(reportMatches([capture(),capture('unknown',{kills:null})]))[0].averageKills,3)
})

test('partial career ratios use matching maps and missing ratings cannot remove a rank', () => {
  const first = ratedCapture('first', 4, 1.5, 4, 300, 1, 20, 10)
  const interrupted = ratedCapture('interrupted', 16, null, 14, null, null, 40, 4)
  interrupted.result.statistics.players[0].roundsSurvived = null
  const player = rankPlayers(reportMatches([first, interrupted]))[0]
  assert.equal(player.kills, 18)
  assert.equal(player.matches, 2)
  assert.equal(player.rating, 1.5)
  assert.equal(player.ratingMaps, 1)
  assert.equal(player.rank, 1)
  assert.equal(player.adr, 75)
  assert.equal(player.assistsPerRound, 0.25)
  assert.equal(player.survival, 0.75)
  assert.equal(player.accuracy, 14 / 60)
  assert.equal(player.change, null)
  const unknown = rankPlayers(reportMatches([capture('unknown', { kills: null, deaths: null })]))[0]
  assert.equal(unknown.kills, null)
  assert.equal(unknown.rating, null)
  assert.equal(unknown.rank, null)
})
