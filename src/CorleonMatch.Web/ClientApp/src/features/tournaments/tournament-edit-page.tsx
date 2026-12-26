import { ContentState } from '@/components/organisms/content-state'
import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetAgentTournament } from '@/api/generated/agent-tournament/agent-tournament'
import { TournamentEditor } from './tournament-editor'
export function TournamentEditPage({ readOnly = false }: { readOnly?: boolean }) {
  const { id = '' } = useParams()
  const { t } = useTranslation()
  const query = useGetAgentTournament(id)
  if (query.isPending) return <ContentState page mode="loading" message={t('common.loading')} />
  if (query.isError) return <ContentState page mode="error" message={t('common.connectionError')} />
  return <TournamentEditor key={query.data.tournament.version} detail={query.data} readOnly={readOnly || query.data.tournament.status !== 'Upcoming'} />
}
