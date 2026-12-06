import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { useTournamentDetails } from './tournament-details-context'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from './tournament-catalog'
import { Map, UsersRound, Server, Radio } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { previewPlayerId } from '@/features/players/player-preview-data'

export function TournamentOverviewPage() {
  const { t, i18n } = useTranslation()
  const { tournament, config, upcoming, players, readyCount } = useTournamentDetails()
  const number = (value: number) => formatNumber(value, resolveLanguage(i18n.resolvedLanguage))
  return <div className="grid min-w-0 gap-3 xl:grid-cols-2">
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-4 text-primary" />{t('tournaments.maps')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-2">
        {config.maps.map((id, index) => { const map = mapCatalog.find(item => item.id === id); return <div key={id} className="flex items-center gap-3 overflow-hidden rounded-lg border bg-background/30 p-2"><span className="w-5 text-center font-semibold text-primary">{number(index + 1)}</span>{map?.image ? <img src={map.image} alt="" className="h-12 w-20 shrink-0 rounded object-cover" /> : <div className="grid h-12 w-20 shrink-0 place-items-center rounded bg-muted"><Map className="size-5 text-muted-foreground" /></div>}<div className="min-w-0 flex-1"><p className="font-medium">{map?.name ?? id}</p><p className="text-xs text-muted-foreground">{number(config.rounds)} {t('tournamentDetails.roundCount')}</p></div><span className="text-xs text-muted-foreground">{t(index < tournament.completedMatches ? 'tournaments.completed' : tournament.status === 'ongoing' && index === tournament.completedMatches ? 'tournaments.ongoing' : 'tournaments.upcoming')}</span></div> })}
      </CardContent></Card>
      <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><UsersRound className="size-4 text-primary" />{t('tournamentDetails.participants')}</CardTitle></CardHeader><CardContent className="flex flex-col gap-2">{players.map((name, index) => <PlayerIdentity key={name} name={name} playerId={previewPlayerId(name)} variant="row" trailing={<span className={index < readyCount ? 'text-xs text-emerald-400' : 'text-xs text-muted-foreground'}>{t(index < readyCount ? 'tournamentDetails.ready' : 'tournamentDetails.notReady')}</span>} />)}</CardContent></Card>
      <Card className="border ring-0 xl:col-span-2"><CardHeader><CardTitle className="flex items-center gap-2"><Server className="size-4 text-primary" />{t('tournamentDetails.operations')}</CardTitle></CardHeader><CardContent className="flex flex-wrap items-center justify-between gap-3"><p className="text-sm text-muted-foreground">{t('tournamentDetails.agentPending')}</p>{!tournament.archived && (upcoming || tournament.status === 'ongoing') && <Button disabled><Radio />{t(upcoming ? 'tournamentDetails.prepareServer' : 'tournamentDetails.matchControls')}</Button>}</CardContent></Card>
    </div>
}
