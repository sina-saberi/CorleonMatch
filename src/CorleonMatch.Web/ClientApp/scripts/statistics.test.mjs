import {registerHooks} from 'node:module'
import {test} from 'node:test'
import assert from 'node:assert/strict'

registerHooks({resolve(specifier,context,next){return next(specifier.startsWith('@/')?new URL('../src/'+specifier.slice(2)+'.ts',import.meta.url).href:specifier,context)}})
const {statisticText,sortedStatisticsPlayers,metricStatuses}=await import('../src/features/tournaments/statistics-presentation.ts')
const {statisticsEnglish:en,statisticsPersian:fa}=await import('../src/localization/statistics.ts')
const metric=(value,status='Complete')=>({value,status,explanation:status})

test('all evidence states have matching English and Persian explanations',()=>{
  assert.deepEqual(Object.keys(en.help).sort(),Object.keys(fa.help).sort())
  assert.deepEqual(Object.keys(en.states).sort(),Object.keys(fa.states).sort())
  for(const status of metricStatuses)for(const resource of [en,fa])assert.ok(resource.states[status].trim())
  for(const resource of [en,fa])for(const value of Object.values(resource.help))assert.ok(value.trim())
})

test('known zero is numeric, undefined ratios and unavailable measurements use a dash, and errors retain their labels',()=>{
  const text=(m,percent=false)=>statisticText(m,'en',s=>en.states[s],0,percent)
  assert.equal(text(metric(0)),'0')
  assert.equal(text(metric(0),true),'0%')
  for(const status of ['NoDeaths','NoKills','NoShots','NotRecorded','NoWinner'])assert.equal(text(metric(null,status)),'—')
  for(const status of ['IncompleteEvidence','PendingAnalysis'])assert.equal(text(metric(null,status)),en.states[status])
  assert.equal(statisticText(metric(1.6656666666666666),'en',s=>en.states[s],2),'1.67')
  assert.equal(statisticText(metric(0),'fa',s=>fa.states[s]),'۰')
})

test('sorting uses unrounded values, keeps missing evidence last and preserves numeric zero',()=>{
  const player=(id,value)=>({userId:id,name:id,team:'Alpha',isBot:false,metrics:{rating:metric(value,value==null?'NotRecorded':'Complete')}})
  const data=[player('missing',null),player('low',.991),player('high',.994),player('zero',0)]
  assert.deepEqual(sortedStatisticsPlayers(data,'rating',false).map(p=>p.userId),['high','low','zero','missing'])
  assert.deepEqual(sortedStatisticsPlayers(data,'rating',true).map(p=>p.userId),['zero','low','high','missing'])
  assert.deepEqual(data.map(p=>p.userId),['missing','low','high','zero'])
})


const { tournamentWinner } = await import('../src/features/tournaments/tournament-result-data.ts')
test('tournament winner follows the aggregate round score, including split map wins', () => {
  const map=(alphaScore,bravoScore,completed=true)=>({alphaScore,bravoScore,completed})
  assert.equal(tournamentWinner([map(5,11),map(10,6)]),'Bravo')
  assert.equal(tournamentWinner([map(11,5),map(6,10)]),'Alpha')
  assert.equal(tournamentWinner([map(9,7),map(9,7),map(0,16)]),'Bravo')
  assert.equal(tournamentWinner([map(5,11),map(11,5)]),'Draw')
  assert.equal(tournamentWinner([map(5,11),map(null,null,false)]),null)
  assert.equal(tournamentWinner([]),null)
})
