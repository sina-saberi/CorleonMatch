import { PlayerActions } from './player-actions'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers, compareMetric } from '@/features/reports/report-data'
import { useState } from 'react'
import { UsersRound, Plus, Search, ArrowDownUp, ChevronLeft, ChevronRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { Card, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { PlayerCatalogItem } from '@/api/generated/models'
import { useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'



const columns = ['name', 'matches', 'kd', 'winRate', 'rating'] as const
type Column = typeof columns[number]
const pageSize = 8

export function PlayersPage() {
    const { t, i18n } = useTranslation()
    const { user } = useSession()
    const administrator = !!user?.roles.includes('Administrator')
    const query = useGetTournamentPlayerCatalog()
    const reports = useHistoricalReports()
    const career = new Map(rankPlayers(reports.data ?? []).map(p => [p.player.id, p]))
    const players = query.data ?? []
    const [search, setSearch] = useState('')
    const [sort, setSort] = useState<Column>('name')
    const [asc, setAsc] = useState(false)
    const [page, setPage] = useState(0)
    const language = resolveLanguage(i18n.resolvedLanguage)
    const n = (value: number | null | undefined, digits = 0) => value == null ? '—' : formatNumber(value, language, { maximumFractionDigits: digits, minimumFractionDigits: digits })
    const value = (p: PlayerCatalogItem, key: Column) => key === 'name' ? p.displayName : reports.isSuccess ? career.get(p.id)?.[key] ?? (key === 'matches' ? 0 : null) : null
    const filtered = players.filter(p => p.displayName.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase())).sort((a, b) => { const x = value(a, sort), y = value(b, sort); return compareMetric(x, y, asc) })
    const pages = Math.max(1, Math.ceil(filtered.length / pageSize))
    const current = Math.min(page, pages - 1)
    return <div className="flex min-w-0 flex-col gap-4">
        <header className="flex flex-wrap items-center justify-between gap-3"><div className="flex items-center gap-3"><div className="grid size-11 shrink-0 place-items-center rounded-xl border border-primary/25 bg-primary/10 text-primary"><UsersRound className="size-6" /></div><div><h1 className="text-2xl font-bold">{t('navigation.players')}</h1><p className="text-sm text-muted-foreground">{t('players.description')}</p></div></div>
            {administrator ? <Button asChild size="lg"><Link to="/players/create"><Plus />{t('players.create')}</Link></Button> : <span title={t('players.adminRequired')}><Button disabled size="lg"><Plus />{t('players.create')}</Button></span>}
        </header>
        <Card className="min-w-0 border ring-0"><CardContent className="flex flex-col gap-3">
            <div className="relative max-w-sm"><Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" /><Input type="search" className="ps-9" value={search} onChange={e => { setSearch(e.target.value); setPage(0) }} placeholder={t('players.search')} aria-label={t('players.search')} /></div>
            <div className="overflow-x-auto [scrollbar-width:thin]"><table className="w-full min-w-[620px] text-sm"><thead><tr className="border-b text-muted-foreground">{columns.map(key => <th key={key} scope="col" aria-sort={sort === key ? (asc ? 'ascending' : 'descending') : 'none'} className={key === 'name' ? 'text-start' : 'text-center'}><Button variant="ghost" size="sm" onClick={() => { setAsc(sort === key ? !asc : key === 'name'); setSort(key); setPage(0) }}>{t(`players.${key}`)}<ArrowDownUp className="size-3" /></Button></th>)}<th scope="col" className="text-end pe-2">{t('players.actions')}</th></tr></thead>
                <tbody>{filtered.slice(current * pageSize, (current + 1) * pageSize).map(p => <tr key={p.id} className="border-b last:border-0"><td className="p-2"><PlayerIdentity name={p.displayName} playerId={p.id} trailing={p.isBot ? <span className="rounded border bg-muted/40 px-1.5 py-0.5 text-xs">{t('operations.bot')}</span> : undefined} /></td>{(['matches', 'kd', 'winRate', 'rating'] as const).map(key => { const metric = value(p, key); return <td key={key} className="text-center tabular-nums">{typeof metric === 'number' ? key === 'winRate' ? formatNumber(metric, language, { style: 'percent', maximumFractionDigits: 1 }) : n(metric, key === 'kd' || key === 'rating' ? 2 : 0) : '—'}</td> })}<td className="text-end pe-2"><PlayerActions player={p} administrator={administrator} self={p.id === user?.id} /></td></tr>)}</tbody></table></div>
            <p className="text-xs text-muted-foreground">{t('reportEvidence.scope')}</p>
            {reports.isError && <p role="alert">{t('common.connectionError')}</p>}
            {query.isPending && <p role="status">{t('common.loading')}</p>}
            {query.isError && <p role="alert">{t('common.connectionError')}</p>}
            {query.isSuccess && !filtered.length && <p className="py-8 text-center text-sm text-muted-foreground">{t('players.empty')}</p>}
            <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3"><span className="text-xs text-muted-foreground">{t('players.count', { countText: n(filtered.length) })}</span><div className="flex items-center gap-2"><Button variant="outline" size="icon-sm" disabled={current === 0} aria-label={t('players.previous')} onClick={() => setPage(current - 1)}><ChevronLeft className="rtl:rotate-180" /></Button><span className="text-xs tabular-nums">{n(current + 1)} / {n(pages)}</span><Button variant="outline" size="icon-sm" disabled={current + 1 >= pages} aria-label={t('players.next')} onClick={() => setPage(current + 1)}><ChevronRight className="rtl:rotate-180" /></Button></div></div>
        </CardContent></Card>
    </div>
}
