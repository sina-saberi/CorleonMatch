import { ContentState } from '@/components/organisms/content-state'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetCasualMatches } from '@/api/generated/casual-matches/casual-matches'
import { Button } from '@/components/ui/button'
import { MatchCard } from '@/components/organisms/match-card'
import { useSession } from '@/features/auth/auth-queries'
import { mapCatalog } from '@/constants/game-catalog'
import { matchKindLabel, matchStatusLabel } from './casual-match-labels'

export function MatchesPage() {
  const { t } = useTranslation()
  const { user } = useSession()
  const matches = useGetCasualMatches({ query: { refetchInterval: 10000 } })
  const canCreate = user?.grantedPermissions?.includes('tournaments.create')

  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-semibold">{t('casualMatches.title')}</h1>
        {canCreate && <Button asChild><Link to="/matches/create">{t('casualMatches.create')}</Link></Button>}
      </div>
      {matches.isPending && <ContentState mode="loading" page message={t('common.loading')} />}
      {matches.isError && <ContentState mode="error" page message={t('common.connectionError')} onRetry={() => void matches.refetch()} />}
      {matches.isSuccess && matches.data?.length === 0 && <ContentState mode="empty" page message={t('casualMatches.empty')} />}
      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        {matches.data?.map(match => (
          <MatchCard key={match.id} name={match.name} image={mapCatalog.find(map => map.id === match.map)?.image}
            status={t(matchStatusLabel(match.status))} href={'/matches/' + match.id} linkLabel={t('tournaments.viewDetails')}>
            <div className="flex flex-wrap justify-between gap-2 text-sm text-muted-foreground">
              <span>{t(matchKindLabel(match.kind))}</span>
              <span>{mapCatalog.find(map => map.id === match.map)?.name ?? match.map}</span>
            </div>
          </MatchCard>
        ))}
      </div>
    </section>
  )
}
