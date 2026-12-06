import { useTournamentDetails } from './tournament-details-context'
import { TournamentConfigurationView } from './tournament-configuration-view'

export function TournamentConfigurationPage() {
  const { config } = useTournamentDetails()
  return <TournamentConfigurationView config={config} />
}
