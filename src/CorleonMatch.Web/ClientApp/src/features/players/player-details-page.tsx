// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { ArrowLeft, ChartNoAxesColumn, Crosshair, Map, History, Settings2, UserRound, Trophy, Swords, Target, TrendingUp } from 'lucide-react'
import { Link, NavLink, Outlet, useParams, Navigate, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { usePlayerPreviewStore } from './player-preview-store'
import { isOwnPlayer, type PlayerProfileContext } from './player-profile-context'
import { PlayerActions } from './player-actions'

const tabs = [{id:'overview',icon:UserRound},{id:'performance',icon:ChartNoAxesColumn},{id:'weapons',icon:Crosshair},{id:'maps',icon:Map},{id:'history',icon:History},{id:'settings',icon:Settings2}] as const

export function PlayerDetailsPage() {
  const {id}=useParams()
  const location=useLocation()
  const {t,i18n}=useTranslation()
  const {user}=useSession()
  const players=usePlayerPreviewStore(s=>s.players)
  const administrator=!!user?.roles.includes('Administrator')
  const own=players.find(p=>isOwnPlayer(p,user))
  const player=id==='me'?own??(user?{id:user.id,name:user.name,username:user.name,email:'',role:administrator?'Administrator' as const:'Player' as const,rating:0,matches:0,kills:0,deaths:0,wins:0,removed:false}:undefined):players.find(p=>p.id===id)
  if(id==='me'&&own)return <Navigate to={'/players/'+own.id+location.pathname.replace(/^\/players\/me(?=\/|$)/,'')+location.search} replace/>
  if(!player)return <Card className="border p-6 ring-0">{t('common.notFound')}</Card>
  const self=id==='me'||isOwnPlayer(player,user)
  const context:PlayerProfileContext={player,self,administrator}
  const language=resolveLanguage(i18n.resolvedLanguage)
  const n=(v:number,options?:Intl.NumberFormatOptions)=>formatNumber(v,language,options)
  const stats=[{label:'rating',icon:TrendingUp,value:n(player.rating)},{label:'kd',icon:Target,value:n(player.deaths?player.kills/player.deaths:player.kills,{minimumFractionDigits:2,maximumFractionDigits:2})},{label:'winRate',icon:Trophy,value:n(player.matches?player.wins/player.matches:0,{style:'percent'})},{label:'matches',icon:Swords,value:n(player.matches)}] as const
  const visible=tabs.filter(tab=>tab.id!=='settings'||((self||administrator)&&!player.removed))
  return <div className="flex min-w-0 flex-col gap-4">
    <Button asChild variant="ghost" className="w-fit"><Link to="/players"><ArrowLeft className="rtl:rotate-180"/>{t('players.back')}</Link></Button>
    <section className="relative isolate overflow-hidden rounded-xl border bg-card p-4 sm:p-6">
      <div className="absolute inset-0 -z-10 bg-linear-to-r from-primary/10 to-transparent"/>
      <div className="flex items-center gap-4">
        <PlayerAvatar name={player.name} src={player.avatar} className="size-20 border-primary/30 text-2xl sm:size-24"/>
        <div className="min-w-0 flex-1"><h1 dir="auto" className="truncate text-2xl font-bold sm:text-3xl">{player.name}</h1><p className="mt-1 text-sm font-medium text-primary">{t(player.rating>=2100?'profile.elite':player.rating>=1700?'profile.veteran':player.rating?'profile.contender':'profile.unranked')}</p><p className="text-xs text-muted-foreground">{t(self?'profile.ownProfile':'navigation.profile')}</p></div>
        <PlayerActions player={player} administrator={administrator} self={self}/>
      </div>
    </section>
    <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 sm:gap-3">{stats.map(({label,icon:Icon,value})=><Card key={label} className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary"/>{t(`players.${label}`)}</div><strong className="text-xl tabular-nums sm:text-2xl">{value}</strong></Card>)}</div>
    <nav aria-label={t('navigation.profile')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{visible.map(({id:key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-1 px-3 py-2 text-xs sm:gap-2 sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4 shrink-0"/>{t(`profile.${key}`)}</NavLink></Button>)}</nav>
    <Outlet context={context}/>
  </div>
}
