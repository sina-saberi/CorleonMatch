import { ArrowLeft, ChartNoAxesColumn, Crosshair, Map, History, Settings2, UserRound, Trophy, Swords, Target, TrendingUp } from 'lucide-react'
import { Link, NavLink, Outlet, useParams, Navigate, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { useGetPlayerProfile } from '@/api/generated/players/players'
import { ApiError } from '@/lib/api'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { rankPlayers } from '@/features/reports/report-data'
import type { PlayerProfileContext } from './player-profile-context'
import { PlayerActions } from './player-actions'

const tabs = [{ id: 'overview', icon: UserRound }, { id: 'performance', icon: ChartNoAxesColumn }, { id: 'weapons', icon: Crosshair }, { id: 'maps', icon: Map }, { id: 'history', icon: History }, { id: 'settings', icon: Settings2 }] as const

export function PlayerDetailsPage() {
    const { id } = useParams()
    const location = useLocation()
    const { t, i18n } = useTranslation()
    const { user } = useSession()
    const playerId = id === 'me' ? user?.id : id
    const query = useGetPlayerProfile(playerId ?? '', { query: { enabled: !!playerId } })
    const reports = useHistoricalReports()
    if (id === 'me' && playerId) return <Navigate to={'/players/' + encodeURIComponent(playerId) + location.pathname.replace(/^\/players\/me(?=\/|$)/, '') + location.search} replace />
    if (query.isPending) return <Card className="border p-6 ring-0" role="status">{t('common.loading')}</Card>
    if (query.isError) return <Card className="border p-6 ring-0" role="alert">{query.error instanceof ApiError && query.error.status === 404 ? t('common.notFound') : t('common.connectionError')}</Card>
    const player = query.data
    if (!player) return <Card className="border p-6 ring-0">{t('common.notFound')}</Card>
    const self = player.id === user?.id
    const administrator = !!user?.grantedPermissions?.includes('users.manage')
    const careerPlayers = rankPlayers(reports.data ?? [])
    const career = careerPlayers.find(p => p.player.id === player.id)
    const matches = (reports.data ?? []).flatMap(match => {
        const entry = match.players.find(p => p.player.id === player.id)
        return entry ? [{ ...match, players: [entry] }] : []
    })
    const context: PlayerProfileContext = { player, career, careerPlayers, matches, reportsAvailable: reports.isSuccess, reportsError: reports.isError, self, administrator }
    const language = resolveLanguage(i18n.resolvedLanguage)
    const n = (v: number | null | undefined, options?: Intl.NumberFormatOptions) => v == null ? '—' : formatNumber(v, language, options)
    const stats = [{ label: 'rating', icon: TrendingUp, value: n(career?.rating, { minimumFractionDigits: 2, maximumFractionDigits: 2 }) }, { label: 'kd', icon: Target, value: n(career?.kd, { minimumFractionDigits: 2, maximumFractionDigits: 2 }) }, { label: 'winRate', icon: Trophy, value: n(career?.winRate, { style: 'percent', maximumFractionDigits: 1 }) }, { label: 'matches', icon: Swords, value: n(reports.isSuccess ? career?.matches ?? 0 : null) }] as const
    const visible = tabs.filter(tab => tab.id !== 'settings' || (!player.isBot && (self || administrator) && !!player.account))

    return (
        <div className="flex min-w-0 flex-col gap-4">
            <Button asChild variant="ghost" className="w-fit"><Link to="/players"><ArrowLeft className="rtl:rotate-180" />{t('players.back')}</Link></Button>
            <section className="relative isolate overflow-hidden rounded-xl border bg-card p-4 sm:p-6">
                <div className="absolute inset-0 -z-10 bg-linear-to-r from-primary/10 to-transparent" />
                <div className="flex items-center gap-3 sm:gap-4">
                    <PlayerAvatar name={player.displayName} src={player.avatarUrl??undefined} className="size-12 border-primary/30 text-lg sm:size-24 sm:text-2xl" />
                    <div className="min-w-0 flex-1 text-start"><h1 className="truncate text-2xl font-bold sm:text-3xl"><bdi dir="auto">{player.displayName}</bdi></h1><p className="mt-1 text-sm font-medium text-primary">{player.isBot ? t('operations.bot') : t(self ? 'profile.ownProfile' : 'navigation.profile')}</p></div>
                    <PlayerActions player={player} administrator={administrator} self={self} />
                </div>
            </section>
            {reports.isError && <Card className="border p-3 text-sm text-destructive ring-0" role="alert">{t('common.connectionError')} <Button size="sm" variant="outline" onClick={() => void reports.refetch()}>{t('common.retry')}</Button></Card>}
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-4 sm:gap-3">{stats.map(({ label, icon: Icon, value }) => <Card key={label} className="min-w-0 gap-2 border p-3 ring-0"><div className="flex items-center gap-2 text-xs text-muted-foreground"><Icon className="size-4 shrink-0 text-primary" />{t(`players.${label}`)}</div><strong className="text-xl tabular-nums sm:text-2xl">{value}</strong></Card>)}</div>
            <nav aria-label={t('navigation.profile')} className="flex gap-1 overflow-x-auto rounded-xl border bg-card p-1 [scrollbar-width:thin]">{visible.map(({ id: key, icon: Icon }) => <Button key={key} asChild variant="ghost" className="h-auto min-h-11 flex-1 shrink-0 gap-1 px-3 py-2 text-xs sm:gap-2 sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none dark:aria-[current=page]:hover:bg-primary"><NavLink to={key} end><Icon className="size-4 shrink-0" />{t(`profile.${key}`)}</NavLink></Button>)}</nav>
            <Outlet context={context} />
        </div>
    )
}
