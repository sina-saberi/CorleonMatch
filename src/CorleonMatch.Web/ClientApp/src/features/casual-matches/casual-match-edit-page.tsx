import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { useGetCasualMatch, useUpdateCasualMatch } from '@/api/generated/casual-matches/casual-matches'
import { ContentState } from '@/components/organisms/content-state'
import { TournamentForm } from '@/features/tournaments/tournament-form'
import type { TournamentCreateValues } from '@/features/tournaments/tournament-create-schema'
import { ApiError } from '@/lib/api'
import { useFeedbackToast } from '@/lib/use-feedback-toast'
import { resolveLanguage } from '@/localization/i18n'
import { casualMatchFormValues, casualMatchSettings } from './casual-match-form-data'
import { deathmatchKind, matchKindLabel } from './casual-match-labels'
import { refreshCasualMatch } from './casual-match-queries'

export function CasualMatchEditPage() {
  const { id = '' } = useParams()
  const { t, i18n } = useTranslation()
  const cache = useQueryClient()
  const query = useGetCasualMatch(id, { query: { enabled: !!id } })
  const update = useUpdateCasualMatch({ mutation: { retry: false } })
  const feedback = useFeedbackToast()
  const match = query.data
  const mode = match?.kind === deathmatchKind ? 'deathmatch' : 'casual'

  async function save(values: TournamentCreateValues) {
    if (!match?.canEditConfiguration || update.isPending) return
    feedback.clear()
    try {
      await update.mutateAsync({ id, data: { id, expectedVersion: match.version, ...casualMatchSettings(values, mode) } })
      feedback.show(t('adminSettings.saved'), 'success')
      await refreshCasualMatch(cache, id)
    } catch (error) {
      feedback.show(t(error instanceof ApiError && error.status === 409 ? 'casualMatches.changed'
        : error instanceof ApiError && error.status === 400 ? 'casualMatches.configurationInvalid'
        : error instanceof ApiError && error.status === 403 ? 'matchResults.OperationForbidden' : 'common.connectionError'), 'error')
      if (error instanceof ApiError && error.status === 409) await refreshCasualMatch(cache, id)
    }
  }

  if (query.isPending) return <ContentState page mode="loading" />
  if (query.isError || !match) return <ContentState page mode="error" onRetry={() => void query.refetch()} />
  return <>
    <TournamentForm key={match.version} mode={match.canEditConfiguration ? 'edit' : 'readonly'} matchMode={mode}
      initialValues={casualMatchFormValues(resolveLanguage(i18n.resolvedLanguage), match)} back={'/matches/' + id} onSave={save}
      generalFields={<p className="text-sm text-muted-foreground">{t('casualMatches.mode')}: {t(matchKindLabel(match.kind))}</p>} />
    {feedback.viewport}
  </>
}
