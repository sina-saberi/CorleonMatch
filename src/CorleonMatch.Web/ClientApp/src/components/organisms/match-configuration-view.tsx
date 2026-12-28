import type { ReactNode } from 'react'
import { CalendarDays, Settings2, Swords, Map, ShieldBan } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { SettingRows } from '@/components/molecules/setting-rows'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog, weaponCatalog } from '@/constants/game-catalog'

export function ConfigurationMapList({ ids }: { ids: string[] }) {
  const { i18n } = useTranslation()
  return <div className="flex flex-wrap gap-2">{ids.map((id, index) => <span key={id} className="flex items-center gap-2 rounded-md border bg-background/40 px-2.5 py-1.5 text-sm"><span className="text-primary tabular-nums">{formatNumber(index + 1, resolveLanguage(i18n.resolvedLanguage))}</span>{mapCatalog.find(map => map.id === id)?.name ?? id}</span>)}</div>
}

export function ConfigurationWeapons({ ids }: { ids: string[] }) {
  return <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,7rem),1fr))] gap-2">{ids.map(id => { const weapon = weaponCatalog.find(item => item.id === id); return <div key={id} className="flex min-w-0 flex-col items-center gap-2 rounded-lg border bg-background/30 p-2">{weapon && <img src={weapon.image} alt="" className="h-8 w-full max-w-20 object-contain brightness-0 invert" />}<span className="text-center text-xs">{weapon?.name ?? id}</span></div> })}</div>
}

type Row = { label: string; value: string }
type Props = { general: Row[]; match: Row[]; server: Row[]; maps: string[]; restrictedWeapons: string[]; children?: ReactNode }

export function MatchConfigurationView({ general, match, server, maps, restrictedWeapons, children }: Props) {
  const { t } = useTranslation()
  return <div className="grid min-w-0 items-start gap-3 lg:grid-cols-2">
    <div className="flex min-w-0 flex-col gap-3">
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><CalendarDays className="size-5 text-primary" />{t('createTournament.general')}</CardTitle></CardHeader><CardContent><SettingRows rows={general} /></CardContent></Card>
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Swords className="size-5 text-primary" />{t('createTournament.matchSettings')}</CardTitle></CardHeader><CardContent><SettingRows rows={match} /></CardContent></Card>
      {server.length > 0 && <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Settings2 className="size-5 text-primary" />{t('createTournament.serverSettings')}</CardTitle></CardHeader><CardContent><SettingRows rows={server} /></CardContent></Card>}
    </div>
    <div className="flex min-w-0 flex-col gap-3">
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-5 text-primary" />{t('createTournament.matchOrder')}</CardTitle></CardHeader><CardContent><ConfigurationMapList ids={maps} /></CardContent></Card>
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><ShieldBan className="size-5 text-primary" />{t('createTournament.weaponRestrictions')}</CardTitle></CardHeader><CardContent>{restrictedWeapons.length ? <ConfigurationWeapons ids={restrictedWeapons} /> : <p className="text-sm text-muted-foreground">{t('tournamentDetails.noRestrictions')}</p>}</CardContent></Card>
      {children}
    </div>
  </div>
}
