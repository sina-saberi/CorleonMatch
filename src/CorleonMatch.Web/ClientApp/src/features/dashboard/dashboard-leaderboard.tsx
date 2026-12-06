import { Crown, UserRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

const players = [
  { name: 'sina corleon', rating: 2185 },
  { name: 'NightWolf', rating: 2070 },
  { name: '7Reza', rating: 1985 },
  { name: 'DarK', rating: 1860 },
  { name: 'V1per', rating: 1720 },
]

export function DashboardLeaderboard() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.topPlayers')}<Crown className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col divide-y">
        {players.map((player, index) => (
          <div key={player.name} className="flex min-w-0 items-center gap-2 py-2 first:pt-0 last:pb-0">
            <span className="w-5 shrink-0 text-center text-xs font-bold tabular-nums text-primary">{formatNumber(index + 1, language)}</span>
            <div className="grid size-8 shrink-0 place-items-center rounded-full border bg-muted text-muted-foreground"><UserRound className="size-4" /></div>
            <span dir="auto" className="min-w-0 flex-1 truncate text-xs font-medium">{player.name}</span>
            <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{formatNumber(player.rating, language)}</span>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}