import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetCasualMatches } from '@/api/generated/casual-matches/casual-matches'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { useSession } from '@/features/auth/auth-queries'
import { mapCatalog } from '@/features/tournaments/tournament-catalog'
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
      {matches.isPending && <p role="status">{t('common.loading')}</p>}
      {matches.isError && <p role="alert">{t('common.connectionError')}</p>}
      {matches.data?.length === 0 && <p className="text-muted-foreground">{t('casualMatches.empty')}</p>}
      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        {matches.data?.map(match => (
          <Card key={match.id}>
            <CardHeader>
              <CardTitle><Link className="hover:underline focus-visible:underline" to={match.id}>{match.name}</Link></CardTitle>
            </CardHeader>
            <CardContent className="flex flex-wrap justify-between gap-2 text-sm text-muted-foreground">
              <span>{t(matchKindLabel(match.kind))} · {mapCatalog.find(map => map.id === match.map)?.name ?? match.map}</span>
              <span>{t(matchStatusLabel(match.status))}</span>
            </CardContent>
          </Card>
        ))}
      </div>
    </section>
  )
}
