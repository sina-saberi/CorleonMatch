import { useMemo, useState } from 'react'
import { CalendarDays, Plus, Search, Trophy, Radio, CheckCircle2, Archive, CircleX, ListFilter, Check } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { Card } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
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

export function TournamentsPage() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const query = useGetTournamentCatalog({query:{refetchInterval:5000}})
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
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-3">
          <div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><Trophy className="size-6" /></div>
          <div>
            <h1 className="text-2xl font-bold">{t('navigation.tournaments')}</h1>
            <p className="text-sm text-muted-foreground">{t('tournaments.description')}</p>
          </div>
        </div>
        {user?.roles.includes('Administrator') && <Button asChild size="lg"><Link to="/tournaments/create"><Plus />{t('tournaments.create')}</Link></Button>}
      </header>
      <div className="flex w-full min-w-0 items-center gap-2 rounded-xl border bg-card p-3">
        <div className="relative min-w-0 flex-1 sm:max-w-sm">
          <Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input type="search" value={search} onChange={event => setSearch(event.target.value)} className="ps-9" placeholder={t('tournaments.search')} aria-label={t('tournaments.search')} />
        </div>
        <Popover open={moreOpen} onOpenChange={setMoreOpen}>
          <PopoverTrigger asChild>
            <Button variant={filter === 'all' ? 'outline' : 'default'} size="icon" className="shrink-0 sm:ms-auto" aria-label={t('tournaments.filter') + ': ' + t(`tournaments.${filter}`)} title={t(`tournaments.${filter}`)}>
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
      </div>
      {query.isPending && <p role="status">{t('common.loading')}</p>}
      {query.isError && <p role="alert">{t('common.connectionError')}</p>}
      {filtered.length ? <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-4">{filtered.map(tournament => <TournamentCard key={tournament.id} tournament={tournament} />)}</div> : (
        <Card className="items-center gap-3 border p-8 text-center ring-0">
          <Trophy className="size-8 text-muted-foreground" />
          <h2 className="font-semibold">{t('tournaments.empty')}</h2>
          <Button variant="outline" onClick={() => { setSearch(''); setFilter('all') }}>{t('tournaments.clearFilters')}</Button>
        </Card>
      )}
    </div>
  )
}
