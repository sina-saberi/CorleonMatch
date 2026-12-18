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
const fixture=process.env.STATISTICS_RENDER_REPORT

test('real acceptance report renders in English and Persian without blank award or metric placeholders',async()=>{
  assert.ok(fixture,'Set STATISTICS_RENDER_REPORT to the supported acceptance command output.')
  const report=JSON.parse(readFileSync(fixture,'utf8'))
  globalThis.statisticsTestContext={results:report,resultsPending:false,resultsError:false}
  for(const [language,resource] of [['en',en],['fa',fa]]){
    const instance=i18next.createInstance()
    await instance.init({lng:language,resources:{[language]:{translation:resource}},interpolation:{escapeValue:false}})
    const html=renderToStaticMarkup(React.createElement(I18nextProvider,{i18n:instance},React.createElement(TournamentStatisticsPage)))
    assert.ok(html.includes(resource.statisticsPage.weaponPerformance))
    assert.ok(html.includes(resource.statisticsPage.states.NotRecorded))
    for(const award of report.statistics.awards)for(const winner of award.winners)assert.ok(html.includes(winner.name))
    assert.equal(html.includes('>—<'),false)
    assert.ok(html.includes('aria-sort="descending"'))
    assert.ok(html.includes('aria-label="'+resource.statisticsPage.helpLabel.replace('{{statistic}}',resource.tournamentStats.mvp)))
    writeFileSync(new URL('./rendered-'+language+'.html',pathToFileURL(fixture)),html)
  }
})
