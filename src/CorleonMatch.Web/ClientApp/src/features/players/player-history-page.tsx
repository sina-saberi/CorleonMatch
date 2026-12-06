import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerProfile } from './player-profile-context'
import { tournamentPreviews } from '@/features/tournaments/tournament-preview-data'

export function PlayerHistoryPage(){
 const {player}=usePlayerProfile()
 const {t,i18n}=useTranslation()
 const language=resolveLanguage(i18n.resolvedLanguage)
 const [query,setQuery]=useState('')
 const [result,setResult]=useState('all')
 const rows=tournamentPreviews.flatMap(cup=>cup.maps.slice(0,cup.completedMatches).map((map,i)=>({cup,map,i}))).slice(0,player.matches).map((row,i)=>({...row,win:i%3!==1,k:Math.round(player.kills/Math.max(1,player.matches))+i%5,d:Math.round(player.deaths/Math.max(1,player.matches)),a:3+i%4})).filter(row=>(result==='all'||(result==='win')===row.win)&&[row.cup.name,row.map].some(s=>s.toLowerCase().includes(query.toLowerCase())))
 return <Card className="min-w-0 border ring-0"><CardHeader><CardTitle>{t('profile.history')}</CardTitle><div className="flex gap-2"><Input className="max-w-sm" value={query} onChange={e=>setQuery(e.target.value)} placeholder={t('tournaments.search')}/><select className="rounded-lg border bg-background px-2 text-sm" value={result} onChange={e=>setResult(e.target.value)}><option value="all">{t('tournaments.all')}</option><option value="win">{t('profile.win')}</option><option value="loss">{t('profile.loss')}</option></select></div></CardHeader><CardContent className="overflow-x-auto"><table className="w-full min-w-[600px] text-sm"><thead><tr className="border-b text-muted-foreground">{['tournament','date','map','result','kda','ratingChange'].map(key=><th key={key} className="p-2 text-start">{t(`profile.${key as 'tournament'|'date'|'map'|'result'|'kda'|'ratingChange'}`)}</th>)}</tr></thead><tbody>{rows.map(row=><tr key={row.cup.id+row.i} className="border-b last:border-0"><td className="p-3"><Link className="font-medium hover:text-primary hover:underline" to={'/tournaments/'+row.cup.id+'/matches'}>{row.cup.name}</Link></td><td>{formatDateTime(row.cup.date,language,'shortDate')}</td><td>{row.map}</td><td><span className={row.win?'text-emerald-400':'text-destructive'}>{t(row.win?'profile.win':'profile.loss')}</span></td><td className="tabular-nums">{[row.k,row.d,row.a].map(v=>formatNumber(v,language)).join(' / ')}</td><td className={row.win?'text-emerald-400':'text-destructive'}>{row.win?'+':'−'}{formatNumber(row.win?27:14,language)}</td></tr>)}</tbody></table>{!rows.length&&<p className="py-8 text-center text-muted-foreground">{t('profile.noMatches')}</p>}</CardContent></Card>
}
