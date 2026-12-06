import { Shield, Swords } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

const matches = [
  { id: 1, team: 'Alpha', opponent: 'Nova', map: 'Dust2', score: 16, conceded: 8 },
  { id: 2, team: 'Corleon', opponent: 'Vortex', map: 'Inferno', score: 11, conceded: 16 },
  { id: 3, team: 'DustBoyz', opponent: 'Exiled', map: 'Mirage', score: 16, conceded: 14 },
]

export function DashboardRecentMatches() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)

  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.recentMatches')}<Swords className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col justify-between gap-2">
        {matches.map(match => {
          const won = match.score > match.conceded
          return (
            <div key={match.id} className="flex min-w-0 items-center gap-2 rounded-lg border bg-background/30 p-2">
              <Shield className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
              <div className="min-w-0 flex-1">
                <p dir="ltr" className="truncate text-start text-xs font-medium rtl:text-right">{match.team} vs {match.opponent}</p>
                <p className="text-xs text-muted-foreground">{match.map}</p>
              </div>
              <span dir="ltr" className="shrink-0 text-xs font-semibold tabular-nums">{formatNumber(match.score, language)} - {formatNumber(match.conceded, language)}</span>
              <span className={won ? 'shrink-0 rounded bg-emerald-500/15 px-1.5 py-1 text-xs text-emerald-400' : 'shrink-0 rounded bg-destructive/15 px-1.5 py-1 text-xs text-red-400'}>
                {t(won ? 'dashboard.victory' : 'dashboard.defeat')}
              </span>
            </div>
          )
        })}
      </CardContent>
    </Card>
  )
}
