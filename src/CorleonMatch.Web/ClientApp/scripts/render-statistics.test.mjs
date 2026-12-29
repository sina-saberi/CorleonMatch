import {registerHooks} from 'node:module'
import {readFileSync,existsSync,writeFileSync} from 'node:fs'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {transformSync} from 'rolldown/utils'
import React from 'react'
import {renderToStaticMarkup} from 'react-dom/server'
import i18next from 'i18next'
import {I18nextProvider} from 'react-i18next'
import {MemoryRouter,Routes,Route} from 'react-router-dom'
import {QueryClient,QueryClientProvider} from '@tanstack/react-query'

const source=new URL('../src/',import.meta.url)
registerHooks({
  resolve(specifier,context,next){
    let url
    if(specifier.startsWith('@/'))url=new URL(specifier.slice(2),source)
    else if(specifier.startsWith('.')&&context.parentURL?.startsWith(source.href))url=new URL(specifier,context.parentURL)
    if(url){
      for(const extension of ['', '.ts','.tsx','.js'])if(existsSync(fileURLToPath(url)+extension))return next(pathToFileURL(fileURLToPath(url)+extension).href,context)
    }
    return next(specifier,context)
  },
  load(url,context,next){
    if(url.endsWith('/tournament-details-context.ts'))return {format:'module',source:'export function useTournamentDetails(){return globalThis.statisticsTestContext}',shortCircuit:true}
    if(url.endsWith('/localization/i18n.ts'))return {format:'module',source:"export function resolveLanguage(l){return l?.startsWith('fa')?'fa':'en'}",shortCircuit:true}
    if(/\.(png|svg|webp|jpg)$/.test(url))return {format:'module',source:'export default '+JSON.stringify(url),shortCircuit:true}
    if(url.endsWith('.tsx'))return {format:'module',source:transformSync(fileURLToPath(url),readFileSync(fileURLToPath(url),'utf8'),{jsx:{runtime:'automatic'}}).code,shortCircuit:true}
    return next(url,context)
  },
})
const {en}=await import('../src/localization/en.ts')
const {fa}=await import('../src/localization/fa.ts')
const {TournamentStatisticsPage}=await import('../src/features/tournaments/tournament-statistics-page.tsx')
const {PlayersPage}=await import('../src/features/players/players-page.tsx')
const {PlayerDetailsPage}=await import('../src/features/players/player-details-page.tsx')
const {PlayerOverviewPage}=await import('../src/features/players/player-overview-page.tsx')
const {PlayerPerformancePage}=await import('../src/features/players/player-performance-page.tsx')
const {PlayerWeaponsPage}=await import('../src/features/players/player-weapons-page.tsx')
const {PlayerMapsPage}=await import('../src/features/players/player-maps-page.tsx')
const {PlayerHistoryPage}=await import('../src/features/players/player-history-page.tsx')
const {ReportEconomyPage}=await import('../src/features/reports/report-economy-page.tsx')
const {ReportComparisonPage}=await import('../src/features/reports/report-comparison-page.tsx')
const {ReportMapsPage}=await import('../src/features/reports/report-maps-page.tsx')
const {ReportRankingsPage}=await import('../src/features/reports/report-rankings-page.tsx')
const {spatialReport}=await import('../src/features/reports/report-map-data.ts')
const {reportMatches,rankPlayers,filterMatches}=await import('../src/features/reports/report-data.ts')
const {mapCatalog,weaponCatalog}=await import('../src/features/tournaments/tournament-catalog.ts')
const {playerSpending,playerWeaponReport}=await import('../src/features/players/player-report-data.ts')
const {getGetTournamentPlayerCatalogQueryKey}=await import('../src/api/generated/tournament-administration/tournament-administration.ts')
const {getGetPlayerProfileQueryKey}=await import('../src/api/generated/players/players.ts')
const {getGetCurrentUserQueryKey}=await import('../src/api/generated/authentication/authentication.ts')
const {getGetHistoricalResultsQueryKey}=await import('../src/api/generated/reports/reports.ts')
const fixture=process.env.STATISTICS_RENDER_REPORT

test('unavailable awards do not claim that no player was eligible', {skip:!fixture}, async()=>{
  const report=JSON.parse(readFileSync(fixture,'utf8'))
  report.statistics.duels={status:'IncompleteEvidence',pairs:[]}
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const cache=new QueryClient({defaultOptions:{queries:{retry:false}}})
    const render=()=>renderToStaticMarkup(React.createElement(QueryClientProvider,{client:cache},React.createElement(I18nextProvider,{i18n:instance},React.createElement(MemoryRouter,null,React.createElement(TournamentStatisticsPage)))))
    globalThis.statisticsTestContext={results:report,resultsPending:false,resultsError:false}
    for(const award of report.statistics.awards){award.winners=[];award.metric={value:null,status:'IncompleteEvidence',explanation:'ComparisonIncomplete'}}
    assert.equal(render().includes(resource.statisticsPage.noEligiblePlayer),false)
    assert.ok(render().includes(resource.statisticsPage.states.IncompleteEvidence))
    for(const award of report.statistics.awards)award.metric.status='NoWinner'
    assert.ok(render().includes(resource.statisticsPage.noEligiblePlayer))
    cache.clear()
  }
})

test('reconnect gaps retain the global rank and show localized rating map coverage', async()=>{
  const rows=['verified','interrupted'].map((id,index)=>({tournamentId:'cup',tournamentName:'Cup',result:{
    mapMatchId:id,name:'de_dust2',alphaScore:3,bravoScore:1,
    players:[{userId:'player',matchPlayerId:'frozen',name:'Returning player',team:'Alpha',rounds:4,kills:index?14:4,deaths:1}],
    statistics:{formulaVersion:'corleon-rating-v1',players:[{matchPlayerId:'frozen',formulaVersion:'corleon-rating-v1',rating:index?null:1.5}]}
  }}))
  const matches=reportMatches(rows)
  const {Outlet}=await import('react-router-dom')
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const tree=React.createElement(I18nextProvider,{i18n:instance},React.createElement(MemoryRouter,{initialEntries:['/reports/rankings']},React.createElement(Routes,null,
      React.createElement(Route,{path:'reports',element:React.createElement(Outlet,{context:matches})},React.createElement(Route,{path:'rankings',element:React.createElement(ReportRankingsPage)})))))
    const cache=new QueryClient({defaultOptions:{queries:{retry:false}}})
    const html=renderToStaticMarkup(React.createElement(QueryClientProvider,{client:cache},tree))
    assert.ok(html.includes('Returning player'))
    assert.ok(html.includes(language==='en'?'1 / 2 maps':'۱ / ۲ نقشه'))
    assert.ok(html.includes(resource.reports.availableHistory))
    assert.equal(html.includes('reports.metricMaps'),false)
    assert.equal(rankPlayers(matches)[0].rank,1)
    cache.clear()
  }
})

test('heatmap aggregates kill/death cells in world coordinates with player and side filters', ()=>{
  const entries=[{player:{id:'one',name:'One'},team:'Alpha',locations:[
    {kind:'killLocations',roundSequence:1,side:'ct',x:-2,y:1,z:0,count:2},
    {kind:'killLocations',roundSequence:2,side:'t',x:-2,y:1,z:1,count:3},
    {kind:'deathLocations',roundSequence:1,side:'ct',x:0,y:0,z:0,count:1},
    {kind:'movement',roundSequence:1,side:'ct',x:99,y:99,z:0,count:100},
  ],breakdown:null}, {player:{id:'two',name:'Two'},team:'Bravo',locations:null,breakdown:null}]
  const matches=[{id:'map',map:'de_dust2',players:entries,alpha:2,bravo:0,tournament:'tournament',tournamentCompleted:false,date:''}]
  const heatmap=spatialReport(matches,'de_dust2','killLocations')
  assert.deepEqual(heatmap.cells,[{x:-2,y:1,count:5}])
  assert.equal(heatmap.coveredPlayers,1)
  assert.equal(heatmap.totalPlayers,2)
  assert.equal(heatmap.status,'Partial')
  assert.equal(heatmap.matchingEvents,5)
  assert.equal(spatialReport(matches,'de_dust2','killLocations','one').status,'Complete')
  assert.deepEqual(spatialReport(matches,'de_dust2','deathLocations','one').cells,[{x:0,y:0,count:1}])
  assert.equal(spatialReport(matches,'de_dust2','killLocations','two').status,'NotRecorded')
  assert.equal(spatialReport(matches,'de_mirage','killLocations').matchingEvents,null)
  const side=filterMatches(matches,{period:'allTime',side:'ct',map:'all',tournament:'all',from:'',to:''},false)
  assert.equal(spatialReport(side,'de_dust2','killLocations','one').matchingEvents,2)
  const empty=[{...matches[0],players:[{...entries[0],locations:[]}]}]
  assert.equal(spatialReport(empty,'de_dust2','killLocations').status,'Complete')
  assert.equal(spatialReport(empty,'de_dust2','killLocations').matchingEvents,0)
  const partialEmpty=[{...matches[0],players:[{...entries[0],locations:[]},entries[1]]}]
  assert.equal(spatialReport(partialEmpty,'de_dust2','killLocations').status,'Partial')
})

test('heatmap global reports renders localized player/mode controls and partial coverage without movement', async()=>{
  const entries=[{id:'one',name:'One',locations:[{kind:'killLocations',roundSequence:1,side:'ct',x:-2,y:1,z:0,count:5}]}, {id:'two',name:'Two',locations:null}]
  const normalized=reportMatches([{tournamentId:'tournament',tournamentName:'Test',result:{name:'de_dust2',mapMatchId:'map',alphaScore:2,bravoScore:0,players:entries.map(p=>({matchPlayerId:p.id,userId:p.id,name:p.name,team:'Alpha'})),statistics:{players:entries.map(p=>({matchPlayerId:p.id,locations:p.locations}))}}}])
  const {Outlet}=await import('react-router-dom')
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const tree=React.createElement(I18nextProvider,{i18n:instance},React.createElement(MemoryRouter,{initialEntries:['/reports/maps']},React.createElement(Routes,null,
      React.createElement(Route,{path:'reports',element:React.createElement(Outlet,{context:normalized})},React.createElement(Route,{path:'maps', element:React.createElement(ReportMapsPage)})))))
    const cache=new QueryClient({defaultOptions:{queries:{retry:false}}})
    const html=renderToStaticMarkup(React.createElement(QueryClientProvider,{client:cache},tree))
    assert.ok(html.includes(resource.tacticalMap.kills))
    assert.ok(html.includes(resource.tournamentStats.player))
    assert.equal(html.includes('Movement'),false)
    assert.equal(html.includes('Living player positions'),false)
    assert.equal(html.includes('reports.'),false)
    assert.equal(html.includes('tacticalMap.'),false)
    assert.ok(html.includes(language==='en'?'Recorded locations cover 1 of 2 player-map records.':'موقعیت‌های ثبت‌شده، ۱ از ۲ رکورد بازیکن در نقشه'))
    cache.clear()
  }
})

test('real acceptance report renders in English and Persian without blank award or metric placeholders',async()=>{
  assert.ok(fixture,'Set STATISTICS_RENDER_REPORT to the supported acceptance command output.')
  const report=JSON.parse(readFileSync(fixture,'utf8'))
  globalThis.statisticsTestContext={results:report,resultsPending:false,resultsError:false}
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const cache=new QueryClient({defaultOptions:{queries:{retry:false,staleTime:Infinity}}})
    const html=renderToStaticMarkup(React.createElement(QueryClientProvider,{client:cache},React.createElement(I18nextProvider,{i18n:instance},React.createElement(MemoryRouter,null,React.createElement(TournamentStatisticsPage)))))
    assert.ok(html.includes(resource.statisticsPage.weaponPerformance))
    const dashStates=['NotRecorded','NoDeaths','NoKills','NoShots','NoWinner']
    if(report.statistics.awards.some(a=>dashStates.includes(a.metric.status))||report.statistics.players.some(p=>['kd','hs','adr','rating'].some(k=>dashStates.includes(p.metrics[k]?.status))))assert.ok(html.includes('>—<'))
    assert.equal(html.includes(resource.statisticsPage.states.NotRecorded),false)
    for(const player of report.statistics.players)assert.ok(html.includes('href="/players/'+encodeURIComponent(player.userId)+'"'))
    for(const award of report.statistics.awards)for(const winner of award.winners)assert.ok(html.includes(winner.name))
    assert.ok(html.includes('aria-sort="descending"'))
    assert.ok(html.includes('aria-label="'+resource.statisticsPage.helpLabel.replace('{{statistic}}',resource.tournamentStats.mvp)))
    writeFileSync(new URL('./rendered-'+language+'.html',pathToFileURL(fixture)),html)
  }
})

test('directory identities and canonical profile routes resolve real human and bot IDs',async()=>{
  const instance=i18next.createInstance()
  await instance.init({lng:'en',resources:{en:{translation:en}},interpolation:{escapeValue:false}})
  const cache=new QueryClient({defaultOptions:{queries:{retry:false,staleTime:Infinity}}})
  const user={id:'human-1',name:'Human Player',roles:['Administrator']}
  const bot={id:'corleon-bot-01',displayName:'Vito',isBot:true}
  const avatarUrl='/api/players/human-1/avatar?version=saved-picture'
  const human={id:user.id,displayName:user.name,isBot:false,avatarUrl}
  cache.setQueryData(getGetCurrentUserQueryKey(),user)
  cache.setQueryData(getGetTournamentPlayerCatalogQueryKey(),[human,bot])
  cache.setQueryData([...getGetHistoricalResultsQueryKey(),'all-pages'],[])
  cache.setQueryData(getGetPlayerProfileQueryKey(human.id),{...human,account:{userName:'human',email:null,roles:user.roles,isDisabled:false,gameIdentity:null,telegram:null}})
  cache.setQueryData(getGetPlayerProfileQueryKey(bot.id),{...bot,account:null})
  const render=(url,component)=>renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},React.createElement(QueryClientProvider,{client:cache},React.createElement(MemoryRouter,{initialEntries:[url]},component))))
  const directory=render('/players',React.createElement(PlayersPage))
  for(const player of [human,bot])assert.ok(directory.includes('href="/players/'+player.id+'"'))
  assert.ok(directory.includes('src="'+avatarUrl+'"'))
  assert.ok(directory.includes('>VI</span>'))
  const profile=id=>render('/players/'+id,React.createElement(Routes,null,React.createElement(Route,{path:'players/:id',element:React.createElement(PlayerDetailsPage)})))
  assert.ok(profile(human.id).includes('href="/players/human-1/settings"'))
  assert.ok(profile(human.id).includes('src="'+avatarUrl+'"'))
  const {AppHeader}=await import('../src/components/organisms/app-header.tsx')
  const header=render('/',React.createElement(AppHeader,{name:human.displayName,avatarUrl,signingOut:false,onSignOut:()=>{}}))
  assert.ok(header.includes('src="'+avatarUrl+'"'))
  assert.ok(profile(bot.id).includes(bot.displayName))
  assert.equal(profile(bot.id).includes('href="/players/'+bot.id+'/settings"'),false)
  cache.clear()
})

const careerFixture=process.env.PLAYER_CAREER_REPORT
test('stored historical analyses populate career ratings and all profile report tabs',{skip:!careerFixture},async()=>{
  const raw=JSON.parse(readFileSync(careerFixture,'utf8'))
  const matches=reportMatches(raw)
  const ranked=rankPlayers(matches)
  const candidate=ranked.filter(p=>p.rating!=null&&p.accuracy!=null&&p.kills>0).sort((a,b)=>b.name.localeCompare(a.name))[0]
  assert.ok(candidate,'The acceptance fixture must contain a complete player career.')
  const id=candidate.player.id
  const history=matches.flatMap(m=>{
    const entry=m.players.find(p=>p.player.id===id)
    return entry?[{...m,players:[entry]}]:[]
  })
  const instance=i18next.createInstance()
  await instance.init({lng:'en',resources:{en:{translation:en}},interpolation:{escapeValue:false}})
  const cache=new QueryClient({defaultOptions:{queries:{retry:false,staleTime:Infinity}}})
  cache.setQueryData(getGetCurrentUserQueryKey(),{id:'viewer',name:'Viewer',roles:['Administrator']})
  cache.setQueryData(getGetTournamentPlayerCatalogQueryKey(),ranked.map(p=>({id:p.player.id,displayName:p.name,isBot:true})))
  cache.setQueryData([...getGetHistoricalResultsQueryKey(),'all-pages'],matches)
  cache.setQueryData(getGetPlayerProfileQueryKey(id),{id,displayName:candidate.name,isBot:true,account:null})
  const render=(url,component)=>renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},React.createElement(QueryClientProvider,{client:cache},React.createElement(MemoryRouter,{initialEntries:[url]},component))))
  const tabs={overview:PlayerOverviewPage,performance:PlayerPerformancePage,weapons:PlayerWeaponsPage,maps:PlayerMapsPage,history:PlayerHistoryPage}
  const profile=tab=>render('/players/'+id+'/'+tab,React.createElement(Routes,null,React.createElement(Route,{path:'players/:id',element:React.createElement(PlayerDetailsPage)},React.createElement(Route,{path:tab,element:React.createElement(tabs[tab])}))))
  const rating=new Intl.NumberFormat('en',{minimumFractionDigits:2,maximumFractionDigits:2}).format(candidate.rating)
  const directory=render('/players',React.createElement(PlayersPage))
  assert.ok(directory.includes('href="/players/'+id+'"'))
  assert.ok(directory.includes(rating))
  assert.ok(profile('overview').includes(rating))
  assert.ok(profile('overview').includes(en.profile.achievements))
  assert.ok(profile('performance').includes(new Intl.NumberFormat('en',{style:'percent',maximumFractionDigits:1}).format(candidate.accuracy)))
  for(const match of history){
    const name=mapCatalog.find(m=>m.id===match.map)?.name??match.map
    assert.ok(profile('maps').includes(name))
    assert.ok(profile('history').includes(name))
    assert.ok(profile('history').includes('href="/tournaments/'+match.tournament+'/matches"'))
  }
  const weapons=playerWeaponReport(history)
  assert.ok(weapons.length)
  assert.ok(profile('weapons').includes(weaponCatalog.find(w=>w.id===weapons[0].id)?.name??weapons[0].id))
  cache.clear()
})

const telemetryFixture=process.env.PLAYER_TELEMETRY_REPORT
test('Comparison renders real performance metrics and Tom’s verified-map accuracy',
  {skip:!telemetryFixture||!careerFixture},async()=>{
    const oldMaps=JSON.parse(readFileSync(careerFixture,'utf8'))
    const capture=JSON.parse(readFileSync(telemetryFixture,'utf8'))
    const matches=reportMatches([...oldMaps,...capture.maps.map(result=>({
      tournamentId:capture.tournamentId,tournamentName:'Controlled Flash and Spending Acceptance',
      result:{...result,players:result.players.filter(player=>['Tom','Michael'].includes(player.name))},
    }))])
    const instance=i18next.createInstance()
    await instance.init({lng:'en',resources:{en:{translation:en}},interpolation:{escapeValue:false}})
    const {Outlet}=await import('react-router-dom')
    const routes=React.createElement(Routes,null,
      React.createElement(Route,{path:'reports',element:React.createElement(Outlet,{context:matches})},
        React.createElement(Route,{path:'comparison',element:React.createElement(ReportComparisonPage)})))
    const html=renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},
      React.createElement(MemoryRouter,{initialEntries:['/reports/comparison']},routes)))
    assert.ok(html.includes('30.8% (2 of 3 maps)'))
    for (const key of ['adr','headshots','opening','clutchRate','accuracy']) assert.ok(html.includes(en.profile[key]))
    assert.equal(html.includes(en.reports.skillComparison),false)
    assert.equal(html.includes(en.reports.consistency),false)
  })

test('the Economy tab renders stored purchase telemetry and preserves coverage gaps',
  {skip:!telemetryFixture||!careerFixture},async()=>{
    const oldMaps=JSON.parse(readFileSync(careerFixture,'utf8'))
    const capture=JSON.parse(readFileSync(telemetryFixture,'utf8'))
    const matches=reportMatches([...oldMaps,...capture.maps.map(result=>({
      tournamentId:capture.tournamentId,tournamentName:'Controlled Flash and Spending Acceptance',result,
    }))])
    const instance=i18next.createInstance()
    await instance.init({lng:'en',resources:{en:{translation:en}},interpolation:{escapeValue:false}})
    const {Outlet}=await import('react-router-dom')
    const render=filtered=>renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},
      React.createElement(MemoryRouter,{initialEntries:['/reports/economy']},
        React.createElement(Routes,null,
          React.createElement(Route,{path:'reports',element:React.createElement(Outlet,{context:filtered})},
            React.createElement(Route,{path:'economy',element:React.createElement(ReportEconomyPage)}))))))
    const html=render(matches)
    assert.ok(html.includes('Verified spending covers 1 of 3 maps.'))
    assert.ok(html.includes('>$200.00<'))
    assert.ok(html.includes('>$25.00<'))
    assert.ok(html.includes('>$100.00<'))
    assert.ok(html.includes('>Tom<'))
    assert.ok(render(matches.filter(match=>match.tournament!==capture.tournamentId)).includes(en.reports.spendingEvidenceUnavailable))
  })

test('Tom’s profile renders verified flash throws and spending with covered-map counts',
  {skip:!telemetryFixture||!careerFixture},async()=>{
    const id='corleon-bot-05'
    const oldMaps=JSON.parse(readFileSync(careerFixture,'utf8'))
    const capture=JSON.parse(readFileSync(telemetryFixture,'utf8'))
    const matches=reportMatches([...oldMaps,...capture.maps.map(result=>({
      tournamentId:capture.tournamentId,tournamentName:'Controlled Flash and Spending Acceptance',result,
    }))])
    const playerMaps=matches.flatMap(match=>{
      const player=match.players.find(entry=>entry.player.id===id)
      return player?[{...match,players:[player]}]:[]
    })
    assert.deepEqual(playerSpending(playerMaps,id),{average:100,coveredMaps:1})
    assert.deepEqual(playerMaps.flatMap(match=>match.players.map(player=>player.flashThrows)),[1,null,null])
    const instance=i18next.createInstance()
    await instance.init({lng:'en',resources:{en:{translation:en}},interpolation:{escapeValue:false}})
    const cache=new QueryClient({defaultOptions:{queries:{retry:false,staleTime:Infinity}}})
    cache.setQueryData(getGetCurrentUserQueryKey(),{id:'viewer',name:'Viewer',roles:['Administrator']})
    cache.setQueryData([...getGetHistoricalResultsQueryKey(),'all-pages'],matches)
    cache.setQueryData(getGetPlayerProfileQueryKey(id),{id,displayName:'Tom',isBot:true,account:null})
    const routes=React.createElement(Routes,null,
      React.createElement(Route,{path:'players/:id',element:React.createElement(PlayerDetailsPage)},
        React.createElement(Route,{path:'performance',element:React.createElement(PlayerPerformancePage)})))
    const html=renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},
      React.createElement(QueryClientProvider,{client:cache},
        React.createElement(MemoryRouter,{initialEntries:[`/players/${id}/performance`]},routes))))
    assert.ok(html.includes('>1 (1 of 3 maps)<'))
    assert.ok(html.includes('>$100.00 (1 of 3 maps)<'))
    cache.clear()
  })


test('standalone reports preserve Casual panels and show only individual Deathmatch reports in both languages', async () => {
  const { MatchStatistics } = await import('../src/components/organisms/match-statistics.tsx')
  const known = value => ({ value, status: 'Complete', explanation: 'Complete' })
  const players = ['solo-one', 'solo-two'].map((id, index) => ({ userId: id, name: id, team: index ? 'Bravo' : 'Alpha', isBot: true,
    metrics: Object.fromEntries(['kills', 'deaths', 'kd', 'headshots', 'hs', 'accuracy', 'rating', 'adr'].map(key => [key, known(key === 'accuracy' || key === 'hs' ? .5 : 2)])) }))
  const results = { tournamentId: 'standalone', analysisEnabled: true, publication: 'Draft',
    maps: [{ tournamentMapId: 'map', name: 'de_mirage', completed: true, analysisStatus: 'Succeeded', players: [], rounds: [] }],
    statistics: { formulaVersion: 'deathmatch-v1', players, teams: [], maps: [], weapons: [], weaponCoverage: known(0),
      awards: [{ key: 'mostKills', winners: [{userId:'solo-one', name:'solo-one'}], metric: known(2) }],
      duels: { status: 'Complete', pairs: [{attackerUserId:'solo-one', victimUserId:'solo-two', kills:2, openingKills:0}] } } }
  for (const [language, resource] of [['en', en], ['fa', fa]]) {
    const instance = i18next.createInstance()
    await instance.init({lng:language, resources:{[language]:{translation:resource}}, interpolation:{escapeValue:false}})
    const cache = new QueryClient({defaultOptions:{queries:{retry:false}}})
    const render = deathmatch => renderToStaticMarkup(React.createElement(QueryClientProvider, {client:cache},
      React.createElement(I18nextProvider, {i18n:instance}, React.createElement(MemoryRouter, null,
        React.createElement(MatchStatistics, {results, deathmatch, resultsPending:false, resultsError:false})))) )
    const solo = render(true)
    for (const label of [resource.tournamentStats.leaderboard, resource.statisticsPage.duelMatrix,
      resource.statisticsPage.weaponPerformance, resource.bodyHeatmap.title, resource.tacticalMap.title]) assert.ok(solo.includes(label))
    for (const label of [resource.tournamentStats.comparison, resource.tournamentStats.progression,
      resource.tacticalMap.openingDuels, resource.tournamentStats.adr, resource.tournamentStats.rating]) assert.ok(!solo.includes('>' + label + '<'))
    const casual = render(false)
    assert.ok(casual.includes(resource.tournamentStats.comparison))
    assert.ok(casual.includes(resource.tournamentStats.progression))
    assert.ok(casual.includes(resource.tacticalMap.openingDuels))
    cache.clear()
  }
})
