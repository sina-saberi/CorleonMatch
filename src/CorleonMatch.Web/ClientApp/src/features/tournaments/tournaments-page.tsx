import { ContentState } from '@/components/organisms/content-state'
import { useMemo, useState } from 'react'
import { CalendarDays, Plus, Search, Trophy, Radio, CheckCircle2, Archive, CircleX, ListFilter, Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { TournamentStatus } from './tournament-preview-data'
import { useGetTournamentCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import { catalogPresentation } from './tournament-data'
import { TournamentCard } from './tournament-card'

type Filter = 'all' | 'archived' | TournamentStatus
const filters = [
  { key: 'all', icon: Trophy },
  { key: 'upcoming', icon: CalendarDays },
  { key: 'ongoing', icon: Radio },
  { key: 'completed', icon: CheckCircle2 },
  { key: 'cancelled', icon: CircleX },
  { key: 'aborted', icon: CircleX },
  { key: 'archived', icon: Archive },
] as const

function TournamentCardSkeleton() {
  return <Card aria-hidden="true" className="min-w-0 gap-0 overflow-hidden border py-0 ring-0 motion-safe:animate-pulse">
    <div className="flex h-40 flex-col justify-between bg-muted/50 p-3">
      <div className="h-6 w-20 rounded-md bg-muted" />
      <div className="h-7 w-3/4 rounded bg-muted" />
    </div>
    <CardContent className="flex flex-1 flex-col gap-3 p-4">
      {[0, 1].map(i => <div key={i} className="flex h-5 items-center gap-2"><div className="size-4 rounded bg-muted" /><div className="h-4 w-1/2 rounded bg-muted" /></div>)}
      <div className="flex flex-col gap-1.5">
        <div className="flex h-4 justify-between"><div className="h-3 w-24 rounded bg-muted" /><div className="h-3 w-10 rounded bg-muted" /></div>
        <div className="h-2 rounded-full bg-muted" />
      </div>
      <div className="mt-auto flex items-center gap-1.5 border-t pt-3"><div className="size-4 rounded bg-muted" />{[0, 1, 2].map(i => <div key={i} className="h-6 w-14 rounded bg-muted" />)}</div>
      <div className="mt-auto h-9 w-full rounded-md bg-muted" />
    </CardContent>
  </Card>
}

export function TournamentsPage() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const query = useGetTournamentCatalog()
  const tournamentPreviews = useMemo(() => query.data?.map(catalogPresentation) ?? [], [query.data])
  const [filter, setFilter] = useState<Filter>('all')
  const [search, setSearch] = useState('')
  const [moreOpen, setMoreOpen] = useState(false)
  const filtered = useMemo(() => {
    const query = search.trim().toLocaleLowerCase()
    return tournamentPreviews.filter(item => (filter === 'archived' ? item.archived : !item.archived && (filter === 'all' || item.status === filter)) && (!query || [item.name, ...item.maps].some(value => value.toLocaleLowerCase().includes(query))))
  }, [filter, search, tournamentPreviews])

  return (
    <div className="flex flex-col gap-4">
      <div className="flex w-full min-w-0 items-center gap-2 rounded-xl border bg-card p-3">
        <div className="grid size-9 shrink-0 place-items-center rounded-lg border border-primary/25 bg-primary/10 text-primary" aria-label={t('navigation.tournaments')}><Trophy className="size-5" /></div>
        <div className="relative min-w-0 flex-1 sm:max-w-sm">
          <Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input type="search" value={search} onChange={event => setSearch(event.target.value)} className="ps-9" placeholder={t('tournaments.search')} aria-label={t('tournaments.search')} />
        </div>
        <Popover open={moreOpen} onOpenChange={setMoreOpen}>
          <PopoverTrigger asChild>
            <Button variant={filter === 'all' ? 'outline' : 'default'} size="icon" className="shrink-0" aria-label={t('tournaments.filter') + ': ' + t(`tournaments.${filter}`)} title={t(`tournaments.${filter}`)}>
              <ListFilter className="size-4" />
            </Button>
          </PopoverTrigger>
          <PopoverContent align="end" className="dark w-60 p-1.5">
            {filters.map(({key, icon: Icon}) => {
              const count = tournamentPreviews.filter(item => key === 'archived' ? item.archived : !item.archived && (key === 'all' || item.status === key)).length
              return <Button key={key} variant={filter === key ? 'default' : 'ghost'} className="w-full justify-start gap-2" aria-pressed={filter === key} onClick={() => {setFilter(key);setMoreOpen(false)}}>
                <Icon className="size-4" />{t(`tournaments.${key}`)}
                <span className="ms-auto rounded bg-muted/30 px-1.5 text-xs tabular-nums">{formatNumber(count, language)}</span>
                {filter === key && <Check className="size-4" />}
              </Button>
            })}
          </PopoverContent>
        </Popover>
        {user?.grantedPermissions?.includes('tournaments.create') && <Button asChild size="icon" className="ms-auto shrink-0" aria-label={t('tournaments.create')} title={t('tournaments.create')}><Link to="/tournaments/create"><Plus /></Link></Button>}
      </div>
      {query.isPending && <div role="status" aria-busy="true" aria-label={t('common.loading')} className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">{Array.from({ length: 8 }, (_, i) => <TournamentCardSkeleton key={i} />)}</div>}
      {query.isError && <ContentState mode="error" page onRetry={() => void query.refetch()} message={t('common.connectionError')} />}
      {!query.isPending && !query.isError && (filtered.length ? <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">{filtered.map(tournament => <TournamentCard key={tournament.id} tournament={tournament} />)}</div> : (
        <ContentState page message={t('tournaments.empty')} action={<Button variant="outline" onClick={() => { setSearch(''); setFilter('all') }}>{t('tournaments.clearFilters')}</Button>} />
      ))}
    </div>
  )
}
