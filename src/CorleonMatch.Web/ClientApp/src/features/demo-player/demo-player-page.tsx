import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useGetTournamentReplays } from '@/api/generated/tournament-replays/tournament-replays'
import { SpectatorViewport } from './spectator-viewport'
import { PlaybackControls } from './playback-controls'
import { SpectatorSidebar } from './spectator-sidebar'
import { ReplayPickerDialog } from './replay-picker-dialog'
import { ReplaySession } from './replay-session'
import { ReplayPlaylist } from './replay-playlist'

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function DemoPlayerPage() {
  const { t } = useTranslation()
  const [parameters, setParameters] = useSearchParams()
  const tournamentId = parameters.get('tournamentId') ?? ''
  const captureId = parameters.get('captureId') ?? ''
  const mapId = parameters.get('mapId') ?? ''
  const [choosing, setChoosing] = useState(false)
  const valid = uuid.test(tournamentId)
  const catalog = useGetTournamentReplays(tournamentId, { query: { enabled: valid, retry: false } })
  const replay = catalog.isError ? undefined : captureId ? catalog.data?.replays.find(replay => replay.captureId === captureId)
    : catalog.data?.replays.find(replay => !mapId || replay.tournamentMapId === mapId)
  const roster = useMemo(() => catalog.data?.players.filter(player => player.tournamentMapId === replay?.tournamentMapId) ?? [], [catalog.data, replay?.tournamentMapId])
  const failed = !!tournamentId && !valid || catalog.isError || !!catalog.data && !replay
  const message = failed ? catalog.isError ? t('common.connectionError') : t('demoPlayer.noReplays')
    : catalog.isLoading ? t('demoPlayer.loadingReplay') : undefined
  const choose = () => setChoosing(true)

  return <div className="flex min-w-0 flex-col gap-4 xl:h-full xl:min-h-[460px]">
    <div className="grid min-w-0 gap-4 xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)] xl:grid-cols-[minmax(0,1fr)_20rem]">
      {replay && catalog.data ? <ReplaySession key={tournamentId + ':' + replay.captureId} tournamentId={tournamentId}
        replay={replay} tournamentName={catalog.data.tournamentName} roster={roster} onChoose={choose} playlist={<ReplayPlaylist replays={catalog.data.replays} captureId={replay.captureId} onSelect={next => setParameters({ tournamentId, captureId: next.captureId })} />} /> : <>
        <div className="flex min-h-0 min-w-0 flex-col gap-4">
          <SpectatorViewport onChoose={choose} message={message} error={failed} />
          <PlaybackControls />
        </div>
        <SpectatorSidebar tournamentName={catalog.data?.tournamentName} onChoose={choose} />
      </>}
    </div>
    {choosing && <ReplayPickerDialog open onOpenChange={setChoosing} tournamentId={valid ? tournamentId : ''}
      onSelect={(id, replay) => setParameters({ tournamentId: id, captureId: replay.captureId })} />}
  </div>
}
