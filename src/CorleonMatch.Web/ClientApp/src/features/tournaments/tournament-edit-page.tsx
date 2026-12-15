import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetAgentTournament } from '@/api/generated/agent-tournament/agent-tournament'
import { TournamentEditor } from './tournament-editor'
export function TournamentEditPage({ readOnly = false }: { readOnly?: boolean }) {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const query = useGetAgentTournament(id)
  if (query.isPending) return <p role="status">{t('common.loading')}</p>
  if (query.isError) return <p role="alert">{t('common.connectionError')}</p>
  return <TournamentEditor key={query.data.tournament.version} detail={query.data} readOnly={readOnly || query.data.tournament.status !== 'Upcoming'} />
}
