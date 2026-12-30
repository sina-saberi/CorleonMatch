import { Activity, Archive, ShieldCheck, Send, ScrollText, Settings } from 'lucide-react'
import { Navigate, NavLink, Outlet, useMatch } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'

const tabs=[{key:'general',icon:Settings,permission:null},{key:'roles',icon:ShieldCheck,permission:'roles.manage'},{key:'telegram',icon:Send,permission:'telegram.manage'},{key:'logs',icon:ScrollText,permission:'audit.view'},{key:'monitoring',icon:Activity,permission:null},{key:'archive',icon:Archive,permission:null}] as const
export function SettingsPage(){
 const {t}=useTranslation()
 const {user}=useSession()
 const tab=useMatch('/settings/:tab')?.params.tab
 const allowed=tabs.filter(tab=>tab.permission === null ? user?.roles?.includes('Administrator') : user?.grantedPermissions?.includes(tab.permission))
 if(!allowed.length)return <Navigate to="/" replace/>
 if(!allowed.some(item=>item.key===tab))return <Navigate to={'/settings/'+allowed[0].key} replace/>
 return <div className="flex min-w-0 flex-col gap-4">
  <nav aria-label={t('navigation.settings')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{allowed.map(({key,icon:Icon})=><Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-2 px-3 py-2 text-xs sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4"/>{t(`adminSettings.${key}`)}</NavLink></Button>)}</nav>
  <Outlet/>
 </div>
}
