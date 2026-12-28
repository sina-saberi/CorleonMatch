import { Timer, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { SettingRows } from '@/components/molecules/setting-rows'
import { MatchConfigurationView, ConfigurationMapList, ConfigurationWeapons } from '@/components/organisms/match-configuration-view'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentConfigurationView({ config }: { config: TournamentCreateValues }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value: number) => formatNumber(value, language)
  const status = (value: boolean) => t(value ? 'warmup.on' : 'warmup.off')
  return <MatchConfigurationView general={[
    { label: t('createTournament.name'), value: config.name },
    { label: t('createTournament.date'), value: formatDateTime(config.date, language, 'shortDate') },
    { label: t('createTournament.time'), value: config.time.replace(/[0-9]/g, digit => number(Number(digit))) },
    { label: t('createTournament.description'), value: config.description || '—' },
  ]} match={[
    { label: t('createTournament.rounds'), value: number(config.rounds) },
    { label: t('createTournament.switchAfter'), value: number(config.switchAfter) },
    { label: t('createTournament.capacity'), value: number(config.capacity) },
    { label: t('createTournament.totalRounds'), value: number(config.maps.length * config.rounds) },
    { label: t('tournamentDetails.teamBalance'), value: status(true) },
  ]} server={[
    { label: t('createTournament.roundTime'), value: number(config.roundTime) },
    { label: t('createTournament.buyTime'), value: number(config.buyTime) },
    { label: t('createTournament.freezeTime'), value: number(config.freezeTime) },
    { label: t('createTournament.bombTime'), value: number(config.bombTime) },
    { label: t('createTournament.startMoney'), value: number(config.startMoney) },
    { label: t('createTournament.friendlyFire'), value: status(config.friendlyFire) },
  ]} maps={config.maps} restrictedWeapons={config.restrictedWeapons}>
    <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2"><Timer className="size-5 text-primary" />{t('warmup.title')}<span className="ms-auto text-xs font-normal text-muted-foreground">{status(config.warmup.enabled)}</span></CardTitle></CardHeader>{config.warmup.enabled && <CardContent className="flex flex-col gap-4">
      <div className="flex flex-col gap-3"><p className="text-sm text-muted-foreground">{t('warmup.deathmatch')}</p><SettingRows rows={[
        { label: t('warmup.beforeEveryMap'), value: status(config.warmup.beforeEveryMap) },
        { label: t('warmup.friendlyFire'), value: status(config.warmup.friendlyFire) },
      ]} /><h3 className="text-sm font-semibold">{t('warmup.maps')}</h3>{<ConfigurationMapList ids={config.warmup.maps} />}<p className="flex items-start gap-2 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" />{t('warmup.manualStart')}</p></div>
      <div className="flex flex-col gap-3"><h3 className="text-sm font-semibold">{t('warmup.allowedWeapons')}</h3>{<ConfigurationWeapons ids={config.warmup.allowedWeapons} />}</div>
    </CardContent>}</Card>
  </MatchConfigurationView>
}
