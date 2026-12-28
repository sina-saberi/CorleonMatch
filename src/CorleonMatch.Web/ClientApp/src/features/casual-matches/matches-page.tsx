import { ContentState } from '@/components/organisms/content-state'
import { useState } from 'react'
import { Swords, Search, ListFilter, Plus, Check, Map } from 'lucide-react'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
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

  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState('all')
  const [open, setOpen] = useState(false)
  const statuses = ['all', 'Upcoming', 'Ongoing', 'Completed', 'Aborted', 'Cancelled']
  const label = (status: string) => status === 'all' ? t('tournaments.all') : t(matchStatusLabel(status))
  const filtered = matches.data?.filter(match => (filter === 'all' || match.status === filter) && [match.name, match.map, mapCatalog.find(map => map.id === match.map)?.name ?? ''].some(value => value.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))) ?? []

  return (
    <section className="space-y-4">
      <div className="flex w-full min-w-0 items-center gap-2 rounded-xl border bg-card p-3">
        <div className="grid size-9 shrink-0 place-items-center rounded-lg border border-primary/25 bg-primary/10 text-primary" aria-label={t('casualMatches.title')}><Swords className="size-5" /></div>
        <div className="relative min-w-0 flex-1 sm:max-w-sm">
          <Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input type="search" value={search} onChange={event => setSearch(event.target.value)} className="ps-9" placeholder={t('casualMatches.search')} aria-label={t('casualMatches.search')} />
        </div>
        <Popover open={open} onOpenChange={setOpen}>
          <PopoverTrigger asChild><Button variant={filter === 'all' ? 'outline' : 'default'} size="icon" className="shrink-0" aria-label={t('tournaments.filter') + ': ' + label(filter)}><ListFilter className="size-4" /></Button></PopoverTrigger>
          <PopoverContent align="end" className="dark w-60 p-1.5">{statuses.map(status => <Button key={status} variant={filter === status ? 'default' : 'ghost'} className="w-full justify-start gap-2" aria-pressed={filter === status} onClick={() => {setFilter(status);setOpen(false)}}>{label(status)}<span className="ms-auto text-xs tabular-nums">{matches.data?.filter(match => status === 'all' || match.status === status).length ?? 0}</span>{filter === status && <Check className="size-4" />}</Button>)}</PopoverContent>
        </Popover>
        {canCreate && <Button asChild size="icon" className="ms-auto shrink-0" aria-label={t('casualMatches.create')} title={t('casualMatches.create')}><Link to="/matches/create"><Plus /></Link></Button>}
      </div>
      {matches.isPending && <ContentState mode="loading" page message={t('common.loading')} />}
      {matches.isError && <ContentState mode="error" page message={t('common.connectionError')} onRetry={() => void matches.refetch()} />}
      {matches.isSuccess && filtered.length === 0 && <ContentState mode="empty" page message={t('casualMatches.empty')} />}
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">
        {filtered.map(match => (
          <MatchCard key={match.id} name={match.name} image={mapCatalog.find(map => map.id === match.map)?.image}
            status={t(matchStatusLabel(match.status))} statusClass={match.status === 'Upcoming' ? 'bg-primary text-primary-foreground' : match.status === 'Ongoing' ? 'bg-emerald-700 text-white' : 'bg-muted text-muted-foreground'} href={'/matches/' + match.id} linkLabel={t(match.status === 'Completed' ? 'tournaments.viewResults' : 'tournaments.viewDetails')}>
            <div className="flex items-center gap-2 text-sm">
              <Swords className="size-4 shrink-0 text-primary" />
              <span>{t(matchKindLabel(match.kind))}</span>
            </div>
            <div className="mt-auto flex flex-wrap items-center gap-1.5 border-t pt-3">
              <Map className="size-4 text-muted-foreground" />
              <span className="rounded border bg-muted/40 px-1.5 py-0.5 text-xs">{mapCatalog.find(map => map.id === match.map)?.name ?? match.map}</span>
            </div>
          </MatchCard>
        ))}
      </div>
    </section>
  )
}
