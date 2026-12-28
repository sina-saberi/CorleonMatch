import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Bot, Send, Network, Bell, ShieldCheck } from 'lucide-react'

const Block = ({className = ''}: {className?: string}) => <div className={'rounded bg-muted '+className}/>
export function SettingsLoading({children}: {children: ReactNode}) {
  const {t}=useTranslation()
  return <div role="status" aria-busy="true" aria-label={t('common.loading')}><div aria-hidden="true" className="motion-safe:animate-pulse">{children}</div></div>
}
export function RolesSkeleton({groups}: {groups: readonly {key:string;permissions:readonly unknown[]}[]}) {
  const {t}=useTranslation()
  return <SettingsLoading><div className="flex flex-col gap-4">
    <Card className="border ring-0"><CardHeader><div className="flex items-center justify-between"><CardTitle>{t('adminSettings.roleList')}</CardTitle><Block className="size-8"/></div></CardHeader><CardContent className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">{Array.from({length:3},(_,i)=><div key={i} className="flex items-center gap-3 rounded-md border p-3"><ShieldCheck className="size-5 text-muted-foreground"/><div className="flex flex-1 flex-col gap-1"><Block className="h-4 w-24"/><Block className="h-3 w-20"/><Block className="h-3 w-16"/></div></div>)}</CardContent></Card>
    <Card className="min-w-0 border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><ShieldCheck className="size-5 text-primary"/><Block className="h-5 w-28"/></CardTitle></CardHeader><CardContent className="flex flex-col gap-4"><div className="grid gap-3 sm:grid-cols-2">{['roleName','roleDescription'].map(key=><div key={key} className="flex flex-col gap-2"><span className="text-sm">{t('adminSettings.'+key)}</span><Block className="h-9 w-full"/></div>)}</div><h3 className="font-semibold">{t('adminSettings.permissions')}</h3><div className="grid items-start gap-3 sm:grid-cols-2 xl:grid-cols-4">{groups.map(group=><fieldset key={group.key} className="min-w-0 rounded-xl border p-3"><legend className="px-2 text-sm text-primary">{t('adminSettings.'+group.key)}</legend>{group.permissions.map((_,i)=><div key={i} className="flex items-center gap-3 px-2 py-1.5"><Block className="size-4 shrink-0"/><Block className="h-5 w-32 max-w-full"/></div>)}</fieldset>)}</div><div className="flex justify-between border-t pt-3"><Block className="h-9 w-28"/><Block className="h-9 w-20"/></div></CardContent></Card>
  </div></SettingsLoading>
}
export function TelegramSkeleton() {
  const {t}=useTranslation()
  const field=(key:string)=><div className="flex flex-col gap-2"><span className="text-sm">{t('adminSettings.'+key)}</span><Block className="h-9"/></div>
  const toggle=(key:string)=><div key={key} className="flex items-center justify-between rounded-lg border p-3 text-sm"><span>{t('adminSettings.'+key)}</span><Block className="size-4"/></div>
  const sections=[{key:'bot',Icon:Bot,body:<>{toggle('telegramEnabled')}{field('token')}<Block className="h-4 w-48"/>{toggle('clearToken')}<Block className="h-9 w-36"/></>},{key:'group',Icon:Send,body:<>{field('chatId')}{field('topicId')}<Block className="h-9 w-36"/></>},{key:'proxy',Icon:Network,body:<>{toggle('proxyEnabled')}{field('proxyUrl')}</>},{key:'announcements',Icon:Bell,body:<>{['announce','polls','results','highlights'].map(toggle)}</>}]
  return <SettingsLoading><div className="grid min-w-0 items-stretch gap-3 lg:grid-cols-2">{sections.map(({key,Icon,body})=><Card key={key} className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Icon className="size-5 text-primary"/>{t('adminSettings.'+key)}</CardTitle></CardHeader><CardContent><div className="flex w-full min-w-0 flex-col gap-4">{body}</div></CardContent></Card>)}<div className="flex justify-end lg:col-span-2"><Block className="h-9 w-20"/></div></div></SettingsLoading>
}
export function AuditSkeletonRows({count}: {count:number}) {
  return <>{Array.from({length:count},(_,i)=><tr key={i} aria-hidden="true" className="border-b last:border-0 motion-safe:animate-pulse"><td className="p-3"><Block className="h-4 w-32"/></td><td className="p-3"><Block className="h-4 w-24"/></td><td className="p-3"><Block className="h-6 w-20"/></td><td className="p-3"><div className="space-y-1"><Block className="h-4 w-28"/><Block className="h-3 w-16"/></div></td><td className="p-2"><Block className="ms-auto size-8"/></td></tr>)}</>
}
export function AgentReleaseSkeleton() {
  return <SettingsLoading><div className="rounded-lg border bg-muted/25 p-3"><Block className="h-5 w-44"/></div></SettingsLoading>
}
