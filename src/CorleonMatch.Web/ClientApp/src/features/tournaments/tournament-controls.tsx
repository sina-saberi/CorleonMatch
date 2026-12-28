import { useTranslation } from 'react-i18next'
import type { AgentTournamentDetail } from '@/api/generated/models'
import { MatchControls } from '@/components/organisms/match-controls'
import { useTournamentOperations } from './tournament-operations'

export function TournamentControls({ detail }: { detail: AgentTournamentDetail }) {
  const { t } = useTranslation()
  const { status, mutation } = useTournamentOperations(detail)
  const controls = status.isSuccess && !status.isRefetchError && status.data.available ? status.data.controls ?? null : null
  const warmupRequired = detail.tournament.canManage && ['Upcoming', 'Prepared'].includes(detail.run?.phase ?? detail.tournament.status) &&
    (!detail.warmup.enabled || !detail.maps.length || detail.maps.some(map => !map.warmupEnabled) ||
      (detail.maps.length > 1 && !detail.warmup.beforeEveryMap))

  return <MatchControls controls={controls} pending={mutation.isPending} execute={action => mutation.mutateAsync(action)}
    notice={warmupRequired && <p role="status" className="mt-3 text-xs text-muted-foreground">{t('matchResults.warmupRequired')}</p>} />
}
