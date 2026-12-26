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

  if (catalog.isPending) return <p role="status">{t('common.loading')}</p>
  if (!catalog.data) return <p role="alert">{t('common.connectionError')}</p>

  return <section className="space-y-3">
    <h2 className="text-lg font-semibold">{t('casualMatches.roster')}</h2>
    <p className="text-sm text-muted-foreground">{t('casualMatches.choosePlayers')}</p>
    <TournamentParticipantFields players={catalog.data} teams={teams} disabled={busy}
      onChange={next => {
        const changed = Object.keys({ ...next, ...savedTeams }).some(id => (next[id] || '') !== (savedTeams[id] || ''))
        setDraft(changed ? next : undefined)
        onEditing(changed)
      }} />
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
