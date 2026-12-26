import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { getGetCasualMatchesQueryKey, useCreateCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { Button } from '@/components/ui/button'
import { TournamentForm, type MatchMode } from '@/features/tournaments/tournament-form'
import { tournamentDefaults, type TournamentCreateValues } from '@/features/tournaments/tournament-create-schema'
import { resolveLanguage } from '@/localization/i18n'
import { casualKind, deathmatchKind } from './casual-match-labels'

export function CasualMatchCreatePage() {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [mode, setMode] = useState<MatchMode>('casual')
  const [defaults] = useState(() => {
    const values = tournamentDefaults(resolveLanguage(i18n.resolvedLanguage))
    return {
      ...values, deathmatchMinutes: 5, maps: ['de_dust2'], friendlyFire: false, restrictedWeapons: [],
      warmup: { ...values.warmup, enabled: false, maps: [] },
    }
  })
  const create = useCreateCasualMatch()

  async function save(values: TournamentCreateValues) {
    const { name, description, maps, capacity, restrictedWeapons, friendlyFire, ...settings } = values
    const id = await create.mutateAsync({ data: {
      name, description, map: maps[0], capacity, restrictedWeapons, friendlyFire,
      kind: mode === 'casual' ? casualKind : deathmatchKind,
      ...(mode === 'deathmatch' && { deathmatchMinutes: settings.deathmatchMinutes }),
      ...(mode === 'casual' && {
        rounds: settings.rounds, switchAfter: settings.switchAfter, roundTime: settings.roundTime,
        buyTime: settings.buyTime, freezeTime: settings.freezeTime, bombTime: settings.bombTime, startMoney: settings.startMoney,
      }),
    } })
    void queryClient.invalidateQueries({ queryKey: getGetCasualMatchesQueryKey() })
    navigate('/matches/' + id)
  }

  return <TournamentForm mode="create" matchMode={mode} initialValues={defaults} back="/matches" onSave={save}
    generalFields={<fieldset className="space-y-2">
      <legend className="text-sm font-medium">{t('casualMatches.mode')}</legend>
      <div className="grid gap-2 sm:grid-cols-2">
        {(['casual', 'deathmatch'] as const).map(kind =>
          <Button key={kind} type="button" aria-pressed={mode === kind}
            variant={mode === kind ? 'default' : 'outline'} onClick={() => setMode(kind)}>
            {t(kind === 'casual' ? 'casualMatches.casual' : 'casualMatches.deathmatch')}
          </Button>)}
      </div>
      {mode === 'deathmatch' && <p className="text-sm text-muted-foreground">{t('casualMatches.setupDeathmatch')}</p>}
    </fieldset>}
    participantFields={create.isError && <p role="alert" className="text-destructive">{t('casualMatches.createError')}</p>}
  />
}
