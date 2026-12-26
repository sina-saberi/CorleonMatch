import { Progress } from '@/components/ui/progress'
import { Shuffle } from 'lucide-react'
import { StatisticExplanation } from '@/components/molecules/statistic-explanation'
import { TeamBalanceSkeleton } from '@/components/molecules/team-balance-skeleton'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers } from '@/features/reports/report-data'
import { balanceTeams, ratingsForBalance } from '@/lib/team-balance'
import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import type { CasualMatchDetail } from '@/api/generated/models'
import { useSetCasualMatchRoster } from '@/api/generated/casual-matches/casual-matches'
import { useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import { Button } from '@/components/ui/button'
import { TournamentParticipantFields } from '@/features/tournaments/tournament-participant-fields'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

type Props = {
  match: CasualMatchDetail
  disabled: boolean
  onEditing: (editing: boolean) => void
  onSaved: () => Promise<void>
}

export function CasualMatchRoster({ match, disabled, onEditing, onSaved }: Props) {
  const { t, i18n } = useTranslation()
  const history = useHistoricalReports()
  const catalog = useGetTournamentPlayerCatalog()
  const save = useSetCasualMatchRoster({ mutation: { onSuccess: onSaved } })
  const [draft, setDraft] = useState<Record<string, string>>()
  const savedTeams = Object.fromEntries(match.players.map(player => [player.userId, player.team]))
  const teams = draft ?? savedTeams
  const ids = (side: string) => Object.keys(teams).filter(id => teams[id] === side)
  const alpha = ids('Alpha')
  const bravo = ids('Bravo')
  const limit = Number(match.capacity) / 2
  const overLimit = Math.max(alpha.length, bravo.length) > limit
  const busy = disabled || save.isPending
  const selected = [...alpha, ...bravo]
  const ratings = new Map(rankPlayers(history.data ?? []).flatMap(player => player.rating == null ? [] : [[player.player.id, player.rating] as const]))
  const balance = ratingsForBalance(selected, ratings)
  const totals = [alpha, bravo].map(ids => ids.reduce((sum, id) => sum + (balance.ratings.get(id) ?? 0), 0))
  const total = totals[0] + totals[1]
  const canBalance = history.isSuccess && selected.length > 1 && selected.length <= Number(match.capacity)
  function updateTeams(next: Record<string, string>) {
    const changed = Object.keys({ ...next, ...savedTeams }).some(id => (next[id] || '') !== (savedTeams[id] || ''))
    setDraft(changed ? next : undefined)
    onEditing(changed)
  }

  if (catalog.isPending) return <ContentState mode="loading" message={t('common.loading')} />
  if (!catalog.data) return <ContentState mode="error" message={t('common.connectionError')} />

  return <section className="space-y-3">
    <div className="flex flex-wrap items-center justify-between gap-2">
      <h2 className="flex items-center gap-2 text-lg font-semibold">{t('tournamentDetails.teamBalance')}<StatisticExplanation label={t('tournamentDetails.teamBalance')} explanation={t(balance.estimated ? 'tournamentTeams.estimatedRatings' : 'casualMatches.choosePlayers')} /></h2>
      <Button variant="outline" disabled={busy || !canBalance} onClick={() => {
        const [left, right] = balanceTeams(selected, balance.ratings)
        updateTeams(Object.fromEntries([...left.map(id => [id, 'Alpha']), ...right.map(id => [id, 'Bravo'])]))
      }}><Shuffle />{t('tournamentTeams.autoBalance')}</Button>
    </div>
    {history.isError ? <ContentState mode="error" onRetry={() => void history.refetch()} /> : <div className="space-y-2 rounded-xl border bg-card p-4">
      {history.isPending && history.isFetching ? <TeamBalanceSkeleton variant="casual" /> : <>
      <div className="flex justify-between gap-3 text-xs text-muted-foreground"><span>{t('casualMatches.alpha')}</span><span>{t(balance.estimated ? 'tournamentTeams.estimatedRatingTotal' : 'tournamentTeams.ratingTotal')}</span><span>{t('casualMatches.bravo')}</span></div>
      <Progress value={total ? totals[0] / total * 100 : 50} dir="ltr" className="rtl:-scale-x-100" aria-label={t('tournamentDetails.teamBalance')} />
      <div className="flex justify-between gap-3 text-sm font-semibold tabular-nums">{totals.map((value, index) => <span key={index}>{formatNumber(value, resolveLanguage(i18n.resolvedLanguage), { maximumFractionDigits: 2 })}</span>)}</div>
      </>}
    </div>}
    <TournamentParticipantFields players={catalog.data} teams={teams} disabled={busy}
      onChange={updateTeams} />
    <p className={overLimit ? 'text-sm text-destructive' : 'text-sm text-muted-foreground'}>
      {t('casualMatches.teamLimit', { countText: formatNumber(limit, resolveLanguage(i18n.resolvedLanguage)) })}
    </p>
    {save.isError && <p role="alert" className="text-destructive">{t('casualMatches.rosterError')}</p>}
    <div className="flex gap-2">
      <Button disabled={busy || !draft || !alpha.length || !bravo.length || overLimit}
        onClick={() => save.mutate({ id: match.id, data: { id: match.id, expectedVersion: match.version, alpha, bravo } })}>
        {t('casualMatches.saveRoster')}
      </Button>
      {draft && <Button variant="outline" disabled={busy} onClick={() => {
        setDraft(undefined)
        save.reset()
        onEditing(false)
      }}>{t('casualMatches.cancel')}</Button>}
    </div>
  </section>
}
