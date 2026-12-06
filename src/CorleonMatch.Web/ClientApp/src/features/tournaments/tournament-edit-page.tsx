import { Navigate, useParams } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { TournamentForm } from './tournament-form'
import { useTournamentPreviewStore } from './tournament-preview-store'

export function TournamentEditPage({ readOnly = false }: { readOnly?: boolean }) {
  const { id } = useParams()
  const { user } = useSession()
  const tournament = useTournamentPreviewStore(state => state.tournaments.find(item => item.id === id))
  const configuration = useTournamentPreviewStore(state => id ? state.configurations[id] : undefined)
  const update = useTournamentPreviewStore(state => state.updateConfiguration)
  if (!tournament || !configuration) return <Navigate to="/tournaments" replace />
  const editable = !readOnly && !tournament.archived && user?.roles.includes('Administrator') && tournament.status === 'upcoming'
  return <TournamentForm key={tournament.id} initialValues={configuration} mode={editable ? 'edit' : 'readonly'} back={'/tournaments/' + tournament.id} onSave={values => { if (editable) update(tournament.id, values) }} />
}
