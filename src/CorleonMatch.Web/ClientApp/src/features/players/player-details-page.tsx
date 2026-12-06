import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePlayerPreviewStore } from './player-preview-store'

export function PlayerDetailsPage() {
  const { id } = useParams()
  const { t, i18n } = useTranslation()
  const player = usePlayerPreviewStore(state => state.players.find(item => item.id === id))
  if (!player) return <Card className="border p-6 ring-0">{t('common.notFound')}</Card>
  return <Card className="border ring-0">
    <CardHeader><CardTitle>{t('navigation.profile')}</CardTitle></CardHeader>
    <CardContent className="flex items-center gap-3"><PlayerAvatar name={player.name} /><div className="min-w-0"><h1 dir="auto" className="text-xl font-semibold">{player.name}</h1><p className="text-sm text-muted-foreground">{t('tournamentStats.rating')}: {formatNumber(player.rating, resolveLanguage(i18n.resolvedLanguage))}</p></div></CardContent>
  </Card>
}
