import { Settings, ShieldCheck, Send, ScrollText, MonitorDown } from 'lucide-react'
import { Navigate, NavLink, Outlet, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'

const tabs=[{key:'roles',icon:ShieldCheck,permission:'roles.manage'},{key:'telegram',icon:Send,permission:'telegram.manage'},{key:'logs',icon:ScrollText,permission:'audit.view'},{key:'agent',icon:MonitorDown,permission:null}] as const
export function SettingsPage(){
 const {t}=useTranslation()
 const {user}=useSession()
 const location=useLocation()
 const allowed=tabs.filter(tab=>tab.permission === null ? user?.roles?.includes('Administrator') : user?.grantedPermissions?.includes(tab.permission))
 if(!allowed.length)return <Navigate to="/" replace/>
 if(!allowed.some(tab=>location.pathname.endsWith('/'+tab.key)))return <Navigate to={'/settings/'+allowed[0].key} replace/>
 return <div className="flex min-w-0 flex-col gap-4">
  <header className="flex items-center gap-3"><div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><Settings className="size-6"/></div><div><h1 className="text-2xl font-bold">{t('adminSettings.title')}</h1><p className="text-sm text-muted-foreground">{t('adminSettings.description')}</p></div></header>
  <nav aria-label={t('navigation.settings')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{allowed.map(({key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-2 px-3 py-2 text-xs sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4"/>{t(`adminSettings.${key}`)}</NavLink></Button>)}</nav>
  <Outlet/>
 </div>
}
