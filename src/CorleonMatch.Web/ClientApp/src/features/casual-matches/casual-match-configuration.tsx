import { ContentState } from '@/components/organisms/content-state'
import { useTranslation } from 'react-i18next'
import type { CasualMatchDetail } from '@/api/generated/models'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { mapCatalog, weaponCatalog } from '@/constants/game-catalog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { deathmatchKind } from './casual-match-labels'

export function CasualMatchConfiguration({ match }: { match: CasualMatchDetail }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number | string) => formatNumber(Number(value), language)
  const map = mapCatalog.find(item => item.id === match.map)
  const settings = match.configuration
  if (!settings) return <ContentState mode="error" />
  const keys = match.kind === deathmatchKind ? [] : ['rounds', 'switchAfter', 'roundTime', 'buyTime', 'freezeTime', 'bombTime', 'startMoney'] as const
  return <div className="grid items-start gap-3 lg:grid-cols-2">
    <Card className="overflow-hidden"><CardHeader><CardTitle>{t('createTournament.matchSettings')}</CardTitle></CardHeader><CardContent>
      <dl className="divide-y">{[
        { label: t('createTournament.capacity'), value: number(match.capacity) },
        ...(match.deathmatchMinutes == null ? [] : [{ label: t('casualMatches.mode'), value: t('casualMatches.duration', { duration: number(match.deathmatchMinutes) }) }]),
        ...keys.map(key => ({ label: t(`createTournament.${key}`), value: number(settings[key]) })),
        { label: t('createTournament.friendlyFire'), value: t(settings.friendlyFire ? 'warmup.on' : 'warmup.off') },
      ].map(({ label, value }) => <div key={label} className="flex justify-between gap-3 py-3 text-sm"><dt className="text-muted-foreground">{label}</dt><dd className="font-medium tabular-nums">{value}</dd></div>)}</dl>
    </CardContent></Card>
    <div className="space-y-3"><Card className="overflow-hidden py-0">{map?.image && <img src={map.image} alt="" className="h-44 w-full object-cover" />}<CardContent className="py-4"><h2 className="font-semibold">{map?.name ?? match.map}</h2></CardContent></Card>
      <Card><CardHeader><CardTitle>{t('createTournament.weaponRestrictions')}</CardTitle></CardHeader><CardContent className="flex flex-wrap gap-2">{match.restrictedWeapons.length ? match.restrictedWeapons.map(id => { const weapon = weaponCatalog.find(item => item.id === id); return <span key={id} className="flex items-center gap-2 rounded-lg border p-2 text-sm">{weapon && <img src={weapon.image} alt="" className="h-6 w-16 object-contain" />}{weapon?.name ?? id}</span> }) : <p className="text-sm text-muted-foreground">{t('casualMatches.allowAll')}</p>}</CardContent></Card>
    </div>
  </div>
}
