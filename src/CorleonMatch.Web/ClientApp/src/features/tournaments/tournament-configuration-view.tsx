import { CalendarDays, Settings2, Swords, Map, Timer, ShieldBan, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog, weaponCatalog } from '@/constants/game-catalog'
import type { TournamentCreateValues } from './tournament-create-schema'

function SettingRows({ rows }: { rows: { label: string; value: string }[] }) {
  return <dl className="divide-y">{rows.map(({ label, value }) => <div key={label} className="flex items-start justify-between gap-3 py-2.5 text-sm"><dt className="text-muted-foreground">{label}</dt><dd className="min-w-0 break-words text-end font-medium tabular-nums" dir="auto">{value}</dd></div>)}</dl>
}

export function TournamentConfigurationView({ config }: { config: TournamentCreateValues }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number) => formatNumber(value, language)
  const status = (value: boolean) => t(value ? 'warmup.on' : 'warmup.off')
  const maps = (ids: string[]) => <div className="flex flex-wrap gap-2">{ids.map((id, index) => <span key={id} className="flex items-center gap-2 rounded-md border bg-background/40 px-2.5 py-1.5 text-sm"><span className="text-primary tabular-nums">{number(index + 1)}</span>{mapCatalog.find(map => map.id === id)?.name ?? id}</span>)}</div>
  const weapons = (ids: string[]) => <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,7rem),1fr))] gap-2">{ids.map(id => { const weapon = weaponCatalog.find(item => item.id === id); return <div key={id} className="flex min-w-0 flex-col items-center gap-2 rounded-lg border bg-background/30 p-2">{weapon && <img src={weapon.image} alt="" className="h-8 w-full max-w-20 object-contain brightness-0 invert" />}<span className="text-center text-xs">{weapon?.name ?? id}</span></div> })}</div>
  return <div className="grid min-w-0 items-start gap-3 lg:grid-cols-2">
    <div className="flex min-w-0 flex-col gap-3">
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><CalendarDays className="size-5 text-primary" />{t('createTournament.general')}</CardTitle></CardHeader><CardContent><SettingRows rows={[
      { label: t('createTournament.name'), value: config.name },
      { label: t('createTournament.date'), value: formatDateTime(config.date, language, 'shortDate') },
      { label: t('createTournament.time'), value: config.time.replace(/[0-9]/g, digit => number(Number(digit))) },
      { label: t('createTournament.description'), value: config.description || '—' },
    ]} /></CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Swords className="size-5 text-primary" />{t('createTournament.matchSettings')}</CardTitle></CardHeader><CardContent><SettingRows rows={[
      { label: t('createTournament.rounds'), value: number(config.rounds) },
      { label: t('createTournament.switchAfter'), value: number(config.switchAfter) },
      { label: t('createTournament.capacity'), value: number(config.capacity) },
      { label: t('createTournament.totalRounds'), value: number(config.maps.length * config.rounds) },
      { label: t('tournamentDetails.teamBalance'), value: status(true) },
    ]} /></CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Settings2 className="size-5 text-primary" />{t('createTournament.serverSettings')}</CardTitle></CardHeader><CardContent><SettingRows rows={[
      { label: t('createTournament.roundTime'), value: number(config.roundTime) },
      { label: t('createTournament.buyTime'), value: number(config.buyTime) },
      { label: t('createTournament.freezeTime'), value: number(config.freezeTime) },
      { label: t('createTournament.bombTime'), value: number(config.bombTime) },
      { label: t('createTournament.startMoney'), value: number(config.startMoney) },
      { label: t('createTournament.friendlyFire'), value: status(config.friendlyFire) },
    ]} /></CardContent></Card>
    </div>
    <div className="flex min-w-0 flex-col gap-3">
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-5 text-primary" />{t('createTournament.matchOrder')}</CardTitle></CardHeader><CardContent>{maps(config.maps)}</CardContent></Card>
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><ShieldBan className="size-5 text-primary" />{t('createTournament.weaponRestrictions')}</CardTitle></CardHeader><CardContent>{config.restrictedWeapons.length ? weapons(config.restrictedWeapons) : <p className="text-sm text-muted-foreground">{t('tournamentDetails.noRestrictions')}</p>}</CardContent></Card>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Timer className="size-5 text-primary" />{t('warmup.title')}<span className="ms-auto text-xs font-normal text-muted-foreground">{status(config.warmup.enabled)}</span></CardTitle></CardHeader>{config.warmup.enabled && <CardContent className="flex flex-col gap-4">
      <div className="flex flex-col gap-3"><p className="text-sm text-muted-foreground">{t('warmup.deathmatch')}</p><SettingRows rows={[
        { label: t('warmup.beforeEveryMap'), value: status(config.warmup.beforeEveryMap) },
        { label: t('warmup.friendlyFire'), value: status(config.warmup.friendlyFire) },
      ]} /><h3 className="text-sm font-semibold">{t('warmup.maps')}</h3>{maps(config.warmup.maps)}<p className="flex items-start gap-2 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" />{t('warmup.manualStart')}</p></div>
      <div className="flex flex-col gap-3"><h3 className="text-sm font-semibold">{t('warmup.allowedWeapons')}</h3>{weapons(config.warmup.allowedWeapons)}</div>
    </CardContent>}</Card>
    </div>
  </div>
}
