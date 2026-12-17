// TODO(BACKEND_REPORT): Official ratings/rankings have no accepted publication source; this panel remains empty until real report data is bound.
import { Crown } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { PlayerIdentity } from '@/components/molecules/player-identity'
import { previewPlayers } from '@/features/players/player-preview-data'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

const players = [...previewPlayers].sort((a, b) => b.rating - a.rating).slice(0, 5)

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
          <div key={player.id} className="flex min-w-0 items-center gap-1 py-1 first:pt-0 last:pb-0">
            <span className="w-5 shrink-0 text-center text-xs font-bold tabular-nums text-primary">{formatNumber(index + 1, language)}</span>
            <PlayerIdentity name={player.name} playerId={player.id} className="flex-1 text-xs" trailing={<span className="text-xs tabular-nums text-muted-foreground">{formatNumber(player.rating, language)}</span>} />
          </div>
        ))}
      </CardContent>
    </Card>
  )
}
