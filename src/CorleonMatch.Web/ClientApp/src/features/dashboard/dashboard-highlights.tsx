import { ContentState } from '@/components/organisms/content-state'
import { Crosshair, Crown, Flame, Zap } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useHistoricalReports } from '@/features/reports/report-queries'
import { filterMatches, defaultFilters, rankPlayers } from '@/features/reports/report-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'

export function DashboardHighlights() {
  const { t, i18n } = useTranslation()
  const query = useHistoricalReports()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const matches = filterMatches(query.data ?? [], defaultFilters, language === 'fa')
  const players = rankPlayers(matches)
  const clutches = players.map(p => {
    const entries = matches.flatMap(m => m.players.filter(e => e.player.id === p.player.id))
    return { ...p, bestClutch: entries.some(e => e.bestClutch == null) ? null : Math.max(0, ...entries.map(e => e.bestClutch!)) }
  })
  const leader = (key: 'kills'|'streak'|'bestClutch') => {
    const rows = clutches
    if (!rows.length || rows.some(p => p[key] == null)) return { value: '—', winners: [] }
    const maximum = Math.max(...rows.map(p => p[key]!))
    const eligible = rows.filter(p => p[key] === maximum)
    const wins = Math.max(...eligible.map(p => p.clutchWins ?? 0))
    return { value: formatNumber(maximum, language), winners: maximum > 0 ? eligible.filter(p => key !== 'bestClutch' || p.clutchWins === wins) : [] }
  }
  const records = [
    { label: t('dashboard.mostKills'), icon: Crosshair, ...leader('kills') },
    { label: t('dashboard.bestClutch'), icon: Crown, ...leader('bestClutch') },
    { label: t('dashboard.longestStreak'), icon: Zap, ...leader('streak') },
  ]

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.monthlyHighlights')}<Flame className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="grid flex-1 grid-cols-1 content-center gap-2 sm:grid-cols-3">
        {query.isError && <ContentState mode={query.isPending ? 'loading' : 'error'} message={t(query.isPending ? 'common.loading' : 'common.connectionError')} />}
        {query.isPending ? Array.from({ length: 3 }, (_, i) => <div key={i} aria-hidden="true" className="flex flex-col items-center gap-3 rounded-lg border bg-background/30 px-1 py-4 motion-safe:animate-pulse"><div className="size-7 rounded bg-muted" /><div className="h-5 w-10 rounded bg-muted" /><div className="h-3 w-16 rounded bg-muted" /><div className="h-6 w-full rounded bg-muted" /></div>) : !query.isError && records.map(({ label, icon: Icon, value, winners }) => (
          <div key={label} className="flex min-w-0 flex-col items-center justify-center gap-3 rounded-lg border bg-background/30 px-1 py-4 text-center">
            <Icon className="size-7 text-primary" aria-hidden="true" />
            <span className="text-lg font-bold tabular-nums">{value}</span>
            <span className="text-xs text-muted-foreground">{label}</span>{winners.map(p => <PlayerIdentity key={p.player.id} playerId={p.player.id} name={p.name} className="text-xs"/>)}
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
