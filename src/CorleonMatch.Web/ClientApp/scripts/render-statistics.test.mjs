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
const {getGetTournamentPlayerCatalogQueryKey}=await import('../src/api/generated/tournament-administration/tournament-administration.ts')
const {getGetPlayerProfileQueryKey}=await import('../src/api/generated/players/players.ts')
const {getGetCurrentUserQueryKey}=await import('../src/api/generated/authentication/authentication.ts')
const {getGetHistoricalResultsQueryKey}=await import('../src/api/generated/reports/reports.ts')
const fixture=process.env.STATISTICS_RENDER_REPORT

test('real acceptance report renders in English and Persian without blank award or metric placeholders',async()=>{
  assert.ok(fixture,'Set STATISTICS_RENDER_REPORT to the supported acceptance command output.')
  const report=JSON.parse(readFileSync(fixture,'utf8'))
  globalThis.statisticsTestContext={results:report,resultsPending:false,resultsError:false}
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const html=renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},React.createElement(MemoryRouter,null,React.createElement(TournamentStatisticsPage))))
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
  const human={id:user.id,displayName:user.name,isBot:false}
  cache.setQueryData(getGetCurrentUserQueryKey(),user)
  cache.setQueryData(getGetTournamentPlayerCatalogQueryKey(),[human,bot])
  cache.setQueryData([...getGetHistoricalResultsQueryKey(),'all-pages'],[])
  cache.setQueryData(getGetPlayerProfileQueryKey(human.id),{...human,account:{userName:'human',email:null,roles:user.roles,isDisabled:false,gameIdentity:null,telegram:null}})
  cache.setQueryData(getGetPlayerProfileQueryKey(bot.id),{...bot,account:null})
  const render=(url,component)=>renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},React.createElement(QueryClientProvider,{client:cache},React.createElement(MemoryRouter,{initialEntries:[url]},component))))
  const directory=render('/players',React.createElement(PlayersPage))
  for(const player of [human,bot])assert.ok(directory.includes('href="/players/'+player.id+'"'))
  const profile=id=>render('/players/'+id,React.createElement(Routes,null,React.createElement(Route,{path:'players/:id',element:React.createElement(PlayerDetailsPage)})))
  assert.ok(profile(human.id).includes('href="/players/human-1/settings"'))
  assert.ok(profile(bot.id).includes(bot.displayName))
  assert.equal(profile(bot.id).includes('href="/players/'+bot.id+'/settings"'),false)
  cache.clear()
})
