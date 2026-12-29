import { useTranslation } from 'react-i18next'
import type { CasualMatchDetail } from '@/api/generated/models'
import { MatchConfigurationView } from '@/components/organisms/match-configuration-view'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { deathmatchKind, matchKindLabel } from './casual-match-labels'

export function CasualMatchConfiguration({ match }: { match: CasualMatchDetail }) {
  const { t, i18n } = useTranslation()
  const number = (value: number | string) => formatNumber(Number(value), resolveLanguage(i18n.resolvedLanguage))
  const settings = match.configuration
  const deathmatch = match.kind === deathmatchKind
  return <MatchConfigurationView general={[
    { label: t('createTournament.name'), value: match.name },
    { label: t('casualMatches.mode'), value: t(matchKindLabel(match.kind)) },
    { label: t('createTournament.description'), value: match.description || '—' },
  ]} match={[
    ...(!deathmatch ? [
      { label: t('createTournament.rounds'), value: number(settings.rounds) },
      { label: t('createTournament.switchAfter'), value: number(settings.switchAfter) },
    ] : match.deathmatchMinutes != null ? [{ label: t('casualMatches.deathmatchMinutes'), value: number(match.deathmatchMinutes) }] : []),
    { label: t('createTournament.capacity'), value: number(match.capacity) },
    ...(!deathmatch ? [{ label: t('tournamentDetails.teamBalance'), value: t('warmup.on') }] : []),
  ]} server={[
    ...(!deathmatch ? (['roundTime', 'buyTime', 'freezeTime', 'bombTime', 'startMoney'] as const).map(key => ({ label: t(`createTournament.${key}`), value: number(settings[key]) })) : []),
    ...(deathmatch ? (['randomSpawns', 'freeForAll'] as const).map(key => ({ label: t(`casualMatches.${key}`), value: t(settings[key] ? 'warmup.on' : 'warmup.off') })) : []),
    ...(!deathmatch || !settings.freeForAll ? [{ label: t('createTournament.friendlyFire'), value: t(settings.friendlyFire ? 'warmup.on' : 'warmup.off') }] : []),
  ]} maps={[match.map]} restrictedWeapons={match.restrictedWeapons} />
}
