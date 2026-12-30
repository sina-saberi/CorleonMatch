import { columnPinClassName } from '@/lib/table-column-pinning'
import { deathmatchKind } from './casual-match-labels'
import { MatchDetailSummary } from '@/components/molecules/match-detail-summary'
import { useTranslation } from 'react-i18next'
import { Crosshair, Skull, UsersRound } from 'lucide-react'
import type { CasualMatchDetail } from '@/api/generated/models'
import { ContentState } from '@/components/organisms/content-state'
import { OfflineRadarIllustration } from '@/components/atoms/offline-radar-illustration'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

export function CasualMatchScoreSummary({ match }: { match: CasualMatchDetail }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number | string | null) => value == null ? '—' : formatNumber(Number(value), language, { maximumFractionDigits: 2 })
  const columns = match.kind === deathmatchKind ? ['player', 'kills', 'deaths'] as const : ['player', 'team', 'kills', 'deaths'] as const
  const evidence = match.players.some(player => player.kills != null || player.deaths != null)
  if (!evidence) return <ContentState mode={match.phase === 'Interrupted' || match.status === 'Aborted' ? 'error' : 'empty'} message={t(match.phase === 'Interrupted' ? 'tournamentReportState.interrupted' : match.status === 'Upcoming' ? 'tournamentReportState.unplayed' : 'casualMatches.noReport')} illustration={match.phase === 'Interrupted' ? <OfflineRadarIllustration /> : undefined} />
  const total = (key: 'kills' | 'deaths') => match.players.every(player => player[key] != null) ? match.players.reduce((sum, player) => sum + Number(player[key]), 0) : null
  return <div className="space-y-3">
    <MatchDetailSummary items={[
      { icon: Crosshair, title: t('casualMatches.kills'), value: number(total('kills')) },
      { icon: Skull, title: t('casualMatches.deaths'), value: number(total('deaths')) },
      { icon: UsersRound, title: t('casualMatches.roster'), value: number(match.players.length) },
    ]} />
    <Card><CardHeader><CardTitle>{t('casualMatches.report')}</CardTitle></CardHeader><CardContent className="overflow-x-auto">
      <table className="w-full text-start text-sm" aria-label={t('casualMatches.report')}>
        <thead className="border-b text-muted-foreground"><tr>{columns.map(key => <th key={key} scope="col" className={columnPinClassName(key === 'player' ? 'start' : undefined, 'px-2 py-3 text-start font-medium', true)}>{t(`casualMatches.${key}`)}</th>)}<th scope="col" className="px-2 py-3 text-end font-medium">{t('tournamentStats.kd')}</th></tr></thead>
        <tbody className="divide-y">{[...match.players].sort((a, b) => Number(b.kills ?? -1) - Number(a.kills ?? -1)).map(player => <tr key={player.userId}>
          <td className={columnPinClassName('start', 'px-2 py-3')}><PlayerIdentity className="max-md:max-w-36" playerId={player.userId} name={player.name} /></td>
          {match.kind !== deathmatchKind && <td className="px-2 py-3">{t(player.team === 'Alpha' ? 'casualMatches.alpha' : 'casualMatches.bravo')}</td>}
          <td className="px-2 py-3 tabular-nums">{number(player.kills)}</td><td className="px-2 py-3 tabular-nums">{number(player.deaths)}</td>
          <td className="px-2 py-3 text-end tabular-nums text-primary">{player.kills == null || player.deaths == null || Number(player.deaths) === 0 ? '—' : number(Number(player.kills) / Number(player.deaths))}</td>
        </tr>)}</tbody>
      </table>
    </CardContent></Card>
  </div>
}
