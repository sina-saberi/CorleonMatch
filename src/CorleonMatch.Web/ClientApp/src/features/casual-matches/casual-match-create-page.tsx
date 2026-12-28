import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { getGetCasualMatchesQueryKey, useCreateCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { Button } from '@/components/ui/button'
import { TournamentForm, type MatchMode } from '@/features/tournaments/tournament-form'
import { type TournamentCreateValues } from '@/features/tournaments/tournament-create-schema'
import { resolveLanguage } from '@/localization/i18n'
import { casualKind, deathmatchKind } from './casual-match-labels'
import { casualMatchFormValues, casualMatchSettings } from './casual-match-form-data'

export function CasualMatchCreatePage() {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [mode, setMode] = useState<MatchMode>('casual')
  const [defaults] = useState(() => casualMatchFormValues(resolveLanguage(i18n.resolvedLanguage)))
  const create = useCreateCasualMatch()

  async function save(values: TournamentCreateValues) {
    const id = await create.mutateAsync({ data: {
      ...casualMatchSettings(values, mode), kind: mode === 'casual' ? casualKind : deathmatchKind,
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
