import { useTranslation } from 'react-i18next'
import { Crosshair, Skull, UsersRound } from 'lucide-react'
import type { CasualMatchDetail } from '@/api/generated/models'
import { ContentState } from '@/components/organisms/content-state'
import { OfflineRadarIllustration } from '@/components/atoms/offline-radar-illustration'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function CasualMatchStatistics({ match }: { match: CasualMatchDetail }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number | string | null) => value == null ? '—' : formatNumber(Number(value), language, { maximumFractionDigits: 2 })
  const evidence = match.players.some(player => player.kills != null || player.deaths != null)
  if (!evidence) return <ContentState mode={match.phase === 'Interrupted' || match.status === 'Aborted' ? 'error' : 'empty'} message={t(match.phase === 'Interrupted' ? 'tournamentReportState.interrupted' : match.status === 'Upcoming' ? 'tournamentReportState.unplayed' : 'casualMatches.noReport')} illustration={match.phase === 'Interrupted' ? <OfflineRadarIllustration /> : undefined} />
  const total = (key: 'kills' | 'deaths') => match.players.every(player => player[key] != null) ? match.players.reduce((sum, player) => sum + Number(player[key]), 0) : null
  return <div className="space-y-3">
    <div className="grid grid-cols-3 gap-3">{[
      { icon: Crosshair, label: t('casualMatches.kills'), value: total('kills') },
      { icon: Skull, label: t('casualMatches.deaths'), value: total('deaths') },
      { icon: UsersRound, label: t('casualMatches.roster'), value: match.players.length },
    ].map(({ icon: Icon, label, value }) => <Card key={label} className="min-w-0 gap-2 p-3"><span className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" />{label}</span><strong className="text-xl tabular-nums">{number(value)}</strong></Card>)}</div>
    <Card><CardHeader><CardTitle>{t('casualMatches.report')}</CardTitle></CardHeader><CardContent className="overflow-x-auto">
      <table className="w-full text-start text-sm" aria-label={t('casualMatches.report')}>
        <thead className="border-b text-muted-foreground"><tr>{(['player', 'team', 'kills', 'deaths'] as const).map(key => <th key={key} scope="col" className="px-2 py-3 text-start font-medium">{t(`casualMatches.${key}`)}</th>)}<th scope="col" className="px-2 py-3 text-end font-medium">{t('tournamentStats.kd')}</th></tr></thead>
        <tbody className="divide-y">{[...match.players].sort((a, b) => Number(b.kills ?? -1) - Number(a.kills ?? -1)).map(player => <tr key={player.userId}>
          <td className="px-2 py-3"><PlayerIdentity playerId={player.userId} name={player.name} /></td>
          <td className="px-2 py-3">{t(player.team === 'Alpha' ? 'casualMatches.alpha' : 'casualMatches.bravo')}</td>
          <td className="px-2 py-3 tabular-nums">{number(player.kills)}</td><td className="px-2 py-3 tabular-nums">{number(player.deaths)}</td>
          <td className="px-2 py-3 text-end tabular-nums text-primary">{player.kills == null || player.deaths == null || Number(player.deaths) === 0 ? '—' : number(Number(player.kills) / Number(player.deaths))}</td>
        </tr>)}</tbody>
      </table>
    </CardContent></Card>
  </div>
}
