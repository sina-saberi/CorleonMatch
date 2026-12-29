import { ContentState } from '@/components/organisms/content-state'
import { TournamentParticipantFields } from './tournament-participant-fields'
import { FormField } from '@/components/molecules/form-field'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem } from '@/components/ui/select'
import { Navigate, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import moment from 'moment'
import { useSession } from '@/features/auth/auth-queries'
import { resolveLanguage } from '@/localization/i18n'
import { createTournament, updateTournament, useGetTournamentPlayerCatalog, getGetTournamentCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetDashboardQueryKey } from '@/api/generated/dashboard/dashboard'
import { getGetAgentTournamentsQueryKey, getGetAgentTournamentQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { TournamentForm } from './tournament-form'
import { tournamentDefaults, type TournamentCreateValues } from './tournament-create-schema'
import { detailConfiguration } from './tournament-data'

import type { AgentTournamentDetail, CreateTournamentCommand } from '@/api/generated/models'
export function TournamentEditor({ detail, readOnly = false }: { detail?: AgentTournamentDetail; readOnly?: boolean }) {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const navigate = useNavigate()
  const cache = useQueryClient()
  const administrator = !!user?.grantedPermissions?.includes(detail ? 'tournaments.manage.all' : 'tournaments.create')
  const catalog = useGetTournamentPlayerCatalog({ query: { enabled: administrator } })
  const [defaults] = useState<TournamentCreateValues>(() =>
    detail ? detailConfiguration(detail) : tournamentDefaults(resolveLanguage(i18n.resolvedLanguage)))
  const [host, setHost] = useState(detail?.hostUserId ?? '')
  const [teams, setTeams] = useState<Record<string, string>>(() => Object.fromEntries(detail?.roster.map(p => [p.userId, p.team]) ?? []))
  const [failed, setFailed] = useState(false)
  const save = async (v: TournamentCreateValues) => {
    setFailed(false)
    const instant = moment(`${v.date} ${v.time}`, 'YYYY-MM-DD HH:mm', true).utc()
    try {
      const request: CreateTournamentCommand = { ...v, hostUserId: host || user!.id,
        scheduledDate: instant.format('YYYY-MM-DD'), scheduledTime: instant.format('HH:mm:ss'),
        warmupEnabled: v.warmup.enabled, beforeEveryMap: v.warmup.enabled,
        warmupFriendlyFire: v.warmup.friendlyFire, warmupMaps: v.warmup.enabled ? v.maps : [], warmupWeapons: v.warmup.allowedWeapons }
      const id = detail
        ? await updateTournament(detail.tournament.id, {
            id: detail.tournament.id,
            expectedVersion: detail.tournament.version,
            configuration: {
              ...request,
              alpha: Object.keys(teams).filter(id => teams[id] === 'Alpha'),
              bravo: Object.keys(teams).filter(id => teams[id] === 'Bravo'),
            },
          })
        : await createTournament(request)
      await cache.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() })
      await cache.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() })
      await cache.invalidateQueries({ queryKey: getGetDashboardQueryKey() })
      await cache.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(id) })
      navigate(`/tournaments/${id}`)
    } catch { setFailed(true); throw new Error('Tournament save failed') }
  }
  const players=catalog.data ?? detail?.roster.map(p=>({id:p.userId,displayName:p.displayName,isBot:p.isBot ?? false})) ?? []
  const hosts=players.filter(p=>!p.isBot)
  const hostId=host || user?.id || ''
  if (!hosts.some(p=>p.id===hostId)) hosts.push({id:hostId,displayName:hostId,isBot:false})
  if (!administrator && !readOnly) return <Navigate to="/tournaments" replace />
  if (administrator && catalog.isPending) return <ContentState mode="loading" message={t('common.loading')} />
  if (administrator && catalog.isError) return <ContentState mode="error" message={t('common.connectionError')} />
  return <>
    {failed && <ContentState mode="error" message={t('common.connectionError')} />}
    <TournamentForm initialValues={defaults} mode={readOnly ? 'readonly' : detail ? 'edit' : 'create'} back={detail ? `/tournaments/${detail.tournament.id}` : '/tournaments'} onSave={save}
      generalFields={<FormField id="tournament-host" label={t('operations.host')}><Select disabled={readOnly} value={hostId} onValueChange={setHost}><SelectTrigger id="tournament-host" className="w-full"><SelectValue/></SelectTrigger><SelectContent>{hosts.map(p=><SelectItem key={p.id} value={p.id}>{p.displayName}</SelectItem>)}</SelectContent></Select></FormField>}
      participantFields={detail && <TournamentParticipantFields players={players} teams={teams} onChange={setTeams} disabled={readOnly}/>}
 />
  </>
}


