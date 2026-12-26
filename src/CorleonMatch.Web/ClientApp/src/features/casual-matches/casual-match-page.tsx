import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { useExecuteTournamentOperation, useGetTournamentAgentStatus } from '@/api/generated/tournament-operations/tournament-operations'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { CasualMatchRoster } from './casual-match-roster'
import { mapCatalog, weaponCatalog } from '@/features/tournaments/tournament-catalog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { deathmatchKind, matchKindLabel, matchStatusLabel } from './casual-match-labels'

export function CasualMatchPage() {
  const { id = '' } = useParams()
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const detail = useGetCasualMatch(id, { query: { enabled: !!id, refetchInterval: 3000 } })
  const match = detail.data
  const playable = match?.status === 'Upcoming' || match?.status === 'Ongoing'
  const agent = useGetTournamentAgentStatus(id, {
    query: { enabled: !!match?.canManage && playable, refetchInterval: 3000 },
  })
  const [failure, setFailure] = useState('')
  const operation = useExecuteTournamentOperation({ mutation: {
    onSuccess: async receipt => {
      if (!receipt.succeeded) setFailure(receipt.message ?? t('casualMatches.operationError'))
      await Promise.all([detail.refetch(), agent.refetch()])
    },
    onError: () => setFailure(t('casualMatches.operationError')),
  } })
  const controls = agent.data?.controls

  const [editing, setEditing] = useState(false)

  function execute(action: string) {
    if (!match || operation.isPending) return
    if (action === 'stop' && !window.confirm(t('casualMatches.confirmStop'))) return
    setFailure('')
    operation.mutate({ id, data: { tournamentId: id, expectedVersion: match.version, action } })
  }

  if (detail.isPending) return <p role="status">{t('common.loading')}</p>
  if (!match) return <p role="alert">{t('common.connectionError')}</p>

  function number(value: number | string | null) {
    return value == null ? '—' : formatNumber(Number(value), language)
  }

  return (
    <section className="space-y-4">
      <Link to="/matches" className="text-sm text-primary hover:underline">{t('casualMatches.title')}</Link>
      <header className="space-y-1">
        <h1 className="text-2xl font-semibold">{match.name}</h1>
        <p className="text-sm text-muted-foreground">
          {t(matchKindLabel(match.kind))} · {mapCatalog.find(map => map.id === match.map)?.name ?? match.map} · {t(match.status === 'Upcoming' && !match.players.length ? 'casualMatches.stage' : matchStatusLabel(match.status))}
        </p>
        {match.deathmatchMinutes != null && <p className="text-sm">
          {t('casualMatches.duration', { duration: formatNumber(Number(match.deathmatchMinutes), language) })}
        </p>}
        {match.description && <p className="text-sm">{match.description}</p>}
        <p className="text-sm text-muted-foreground">
          {t('createTournament.weaponRestrictions')} · {weaponCatalog.filter(item => match.restrictedWeapons.includes(item.id)).map(item => item.name).join(', ') || t('casualMatches.allowAll')}
        </p>
      </header>
      {match.status === 'Upcoming' && match.canManage &&
        <CasualMatchRoster key={match.version} match={match} disabled={operation.isPending}
          onEditing={setEditing} onSaved={async () => { await Promise.all([detail.refetch(), agent.refetch()]); setEditing(false) }} />}
      {match.phase === 'Prepared' && <p role="status">{t('casualMatches.waiting')}</p>}
      {match.endpoint && <div className="max-w-sm space-y-2">
        <Label htmlFor="match-connect">{t('casualMatches.connect')}</Label>
        <Input id="match-connect" readOnly dir="ltr" value={'connect ' + match.endpoint} onFocus={event => event.target.select()} />
      </div>}
      {match.canManage && playable && (
        <div className="space-y-2">
          {agent.data && !agent.data.available && <p role="status" className="text-sm text-muted-foreground">{t('casualMatches.offline')}</p>}
          <div className="flex flex-wrap gap-2">
            {controls?.canStart && match.players.length > 0 && !editing && <Button disabled={operation.isPending} onClick={() => execute('start')}>{t('casualMatches.start')}</Button>}
            {controls?.canPause && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('pause')}>{t('casualMatches.pause')}</Button>}
            {controls?.canResume && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('resume')}>{t('casualMatches.resume')}</Button>}
            {controls?.canRecover && <Button variant="outline" disabled={operation.isPending} onClick={() => execute('recover')}>{t('casualMatches.recover')}</Button>}
            {controls?.canFinish && <Button disabled={operation.isPending} onClick={() => execute('finish')}>{t('casualMatches.finish')}</Button>}
            {agent.data?.available && match.status === 'Ongoing' && !['MapComplete','Completed','Stopped'].includes(match.phase ?? '') &&
              <Button variant="outline" disabled={operation.isPending} onClick={() => execute('stop')}>{t('casualMatches.stop')}</Button>}
          </div>
          {failure && <p role="alert" className="text-destructive">{failure}</p>}
        </div>
      )}
      {match.status !== 'Upcoming' && <Card>
        <CardHeader><CardTitle>{t('casualMatches.report')}</CardTitle></CardHeader>
        <CardContent className="space-y-3">
          {match.kind !== deathmatchKind && match.alpha != null && match.bravo != null &&
            <p className="flex flex-wrap gap-x-4 text-lg font-semibold tabular-nums">
              <span>{t('casualMatches.alpha')} {number(match.alpha)}</span>
              <span>{t('casualMatches.bravo')} {number(match.bravo)}</span>
            </p>}
          {match.status !== 'Completed' && <p className="text-sm text-muted-foreground">{t('casualMatches.noReport')}</p>}
          <table className="w-full text-start text-sm" aria-label={t('casualMatches.report')}>
            <thead className="border-b text-muted-foreground"><tr>
              <th scope="col" className="px-2 py-2 text-start font-medium">{t('casualMatches.player')}</th>
              <th scope="col" className="px-2 py-2 text-start font-medium">{t('casualMatches.team')}</th>
              <th scope="col" className="px-2 py-2 text-end font-medium">{t('casualMatches.kills')}</th>
              <th scope="col" className="px-2 py-2 text-end font-medium">{t('casualMatches.deaths')}</th>
            </tr></thead>
            <tbody className="divide-y">{match.players.map(player => (
              <tr key={player.userId}>
                <td className="px-2 py-2">{player.name}</td>
                <td className="px-2 py-2">{t(player.team === 'Alpha' ? 'casualMatches.alpha' : 'casualMatches.bravo')}</td>
                <td className="px-2 py-2 text-end tabular-nums">{number(player.kills)}</td>
                <td className="px-2 py-2 text-end tabular-nums">{number(player.deaths)}</td>
              </tr>
            ))}</tbody>
          </table>
        </CardContent>
      </Card>}
    </section>
  )
}
