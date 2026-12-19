import { UsersRound, Plus, X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { PlayerCatalogItem } from '@/api/generated/models'
type Props={players:PlayerCatalogItem[];teams:Record<string,string>;onChange:(teams:Record<string,string>)=>void;disabled:boolean}
export function TournamentParticipantFields({players,teams,onChange,disabled}:Props) {
  const {t,i18n}=useTranslation()
  return <div className="grid gap-3 sm:grid-cols-2">{(['Alpha','Bravo'] as const).map(side=><Card key={side} className="min-w-0 border ring-0">
    <CardHeader><CardTitle className="flex items-center justify-between gap-2"><span className="flex items-center gap-2"><UsersRound className="size-4 text-primary"/>{t(side==='Alpha'?'operations.alpha':'operations.bravo')}</span><span className="text-xs font-normal text-muted-foreground">{formatNumber(players.filter(p=>teams[p.id]===side).length,resolveLanguage(i18n.resolvedLanguage))}</span></CardTitle></CardHeader>
    <CardContent className="flex flex-col gap-2">{players.filter(p=>teams[p.id]===side).map(p=><div key={p.id} className="flex min-w-0 items-center gap-1 rounded-lg border bg-background/20 p-1.5 text-start text-sm">
      <PlayerIdentity playerId={p.id} name={p.displayName} className="flex-1" trailing={p.isBot?<span className="rounded border bg-muted/40 px-1.5 py-0.5 text-xs">{t('operations.bot')}</span>:undefined}/>
      {!disabled&&<Button type="button" variant="ghost" size="icon-sm" aria-label={t('operations.removeParticipant',{name:p.displayName})} onClick={()=>onChange({...teams,[p.id]:''})}><X className="size-4"/></Button>}
    </div>)}
    {!disabled&&<Popover><PopoverTrigger asChild><Button type="button" variant="outline" size="sm"><Plus/>{t('operations.addParticipant')}</Button></PopoverTrigger><PopoverContent className="dark max-h-80 overflow-y-auto p-1.5">{players.filter(p=>!teams[p.id]).map(p=><Button key={p.id} type="button" variant="ghost" className="w-full justify-start" onClick={()=>onChange({...teams,[p.id]:side})}>{p.displayName}{p.isBot&&<span className="ms-auto rounded border bg-muted/40 px-1.5 text-xs">{t('operations.bot')}</span>}</Button>)}</PopoverContent></Popover>}
    </CardContent>
  </Card>)}</div>
}
