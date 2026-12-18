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

test('missing evidence propagates across maps while observed zero remains zero',()=>{
  const rows=reportMatches([capture(),capture('map-two',{kills:null,deaths:null})])
  const player=rankPlayers(rows)[0]
  assert.equal(player.kills,null)
  assert.equal(player.deaths,null)
  assert.equal(player.kd,null)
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
