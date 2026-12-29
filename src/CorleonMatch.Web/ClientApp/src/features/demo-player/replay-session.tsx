import type { ReactNode } from 'react'
import { lazy, Suspense, useCallback, useMemo, useState } from 'react'
import { cn } from '@/lib/utils'
import { useTranslation } from 'react-i18next'
import type { ReplayRosterPlayer, TournamentReplay } from '@/api/generated/models'
import { Playback } from './engine/playback'
import type { Match } from './engine/replay'
import { assetDownloadPercent, type World } from './engine/assets'
import type { Mode } from './engine/camera'
import { SpectatorViewport } from './spectator-viewport'
import { SpectatorSidebar } from './spectator-sidebar'
import { SpectatorEventFeed, type SpectatorFeedEvent } from './spectator-event-feed'
import { PlaybackControls } from './playback-controls'
import { ReplayAssetProgress } from './replay-asset-progress'
import { indexStatistics, indexRoundScores, initialView, replayTeam, roundWinnerTeam, type ReplayEventRow } from './replay-model'
import { useTournamentReplay } from './use-tournament-replay'
import { useReplayFullscreen } from './use-replay-fullscreen'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { replayObjectiveAt } from './engine/bomb-state'
import { ReplayDefuseProgress } from './replay-objective-hud'

const ReplayCanvas = lazy(() => import('./replay-canvas'))

export function ReplaySession({ tournamentId, replay, tournamentName, roster, onChoose, playlist }: {
  tournamentId: string, replay: TournamentReplay, tournamentName: string,
  roster: ReplayRosterPlayer[], onChoose: () => void, playlist?: ReactNode,
}) {
  const { t, i18n } = useTranslation()
  const data = useTournamentReplay(tournamentId, replay)
  const message = data.download.isError ? t('common.connectionError') : data.failure ? t(`demoPlayer.${data.failure}`)
    : data.download.isPending ? t('demoPlayer.loadingReplay') : data.progress !== undefined
      ? t('demoPlayer.parsingReplay', { progress: formatNumber(data.progress, resolveLanguage(i18n.resolvedLanguage)) }) : t('demoPlayer.loadingReplay')
  if (!data.match) return <>
    <div className="flex min-h-0 min-w-0 flex-col gap-4">
      <SpectatorViewport onChoose={onChoose} message={message} error={data.download.isError || !!data.failure} />
      <PlaybackControls playlist={playlist} />
    </div>
    <SpectatorSidebar tournamentName={tournamentName} mapName={replay.mapName} onChoose={onChoose} />
  </>
  return <DecodedReplay match={data.match} world={data.world} roster={roster} tournamentName={tournamentName}
    mapName={replay.mapName} message={message} assetProgress={data.assetProgress} failed={!!data.failure} onChoose={onChoose} playlist={playlist} />
}

function DecodedReplay({ match, world, roster, tournamentName, mapName, message, assetProgress, failed, onChoose, playlist }: {
  match: Match, world?: World, roster: ReplayRosterPlayer[], tournamentName: string, mapName: string,
  message: string, assetProgress: number, failed: boolean, onChoose: () => void, playlist?: ReactNode,
}) {
  const { t, i18n } = useTranslation()
  const [start] = useState(() => initialView(match))
  const [playback] = useState(() => { const player = new Playback(match); player.seek(start.time); return player })
  const [time, setTime] = useState(start.time)
  const [playing, setPlaying] = useState(false)
  const [selected, setSelected] = useState(start.id)
  const [cameraMode, setCameraMode] = useState<Mode>(start.id < 0 ? 'Free' : 'Eyes')
  const [autoSwitch, setAutoSwitch] = useState(true)
  const [speed, setSpeed] = useState(1)
  const [ready, setReady] = useState(false)
  const { frame, fullscreen, controlsHidden, toggleFullscreen } = useReplayFullscreen()
  const updateTime = useCallback((time: number) => { setTime(time); setPlaying(playback.playing) }, [playback])
  const statistics = useMemo(() => indexStatistics(match, roster), [match, roster])
  const players = statistics(time)
  const alphaSides = new Set(players.filter(player => player.team === 'Alpha' && player.side !== 'unknown').map(player => player.side))
  const bravoSides = new Set(players.filter(player => player.team === 'Bravo' && player.side !== 'unknown').map(player => player.side))
  const alpha = alphaSides.size === 1 ? [...alphaSides][0] : bravoSides.size === 1 ? [...bravoSides][0] === 'T' ? 'CT' : 'T' : null
  const alphaSide = alpha === 'T' || alpha === 'CT' ? alpha : null
  const language = resolveLanguage(i18n.resolvedLanguage)
  const scores = useMemo(() => indexRoundScores(match, roster), [match, roster])
  const currentScore = scores(time)
  const score = currentScore ? formatNumber(currentScore.alpha, language) + ' : ' + formatNumber(currentScore.bravo, language) : undefined
  const teamSizes = useMemo(() => ({
    Alpha: new Set(roster.filter(player => player.team === 'Alpha').map(player => player.userId)).size,
    Bravo: new Set(roster.filter(player => player.team === 'Bravo').map(player => player.userId)).size,
  }), [roster])
  const describe = useCallback((event: Match['events'][number]) => {
    const name = (id: number | undefined) => id === undefined ? t('demoPlayer.unknownPlayer') : match.players[id]?.name ?? t('demoPlayer.unknownPlayer')
    switch (event.type) {
      case 'kill': return { title: name(event.killer) + ' → ' + name(event.victim), detail: event.weapon + (event.headshot ? ' · ' + t('demoPlayer.headshot') : '') }
      case 'bomb': return { title: name(event.player), detail: t(`demoPlayer.bombActions.${event.action}`) }
      case 'round_start': return { title: t('demoPlayer.roundStarted'), detail: '' }
      case 'freeze_end': return { title: t('demoPlayer.freezeEnded'), detail: '' }
      case 'round_end': return { title: t('demoPlayer.roundEnded'), detail: event.winner === 2 ? t('demoPlayer.terrorists') : event.winner === 3 ? t('demoPlayer.counterTerrorists') : '' }
      case 'grenade': return { title: name(event.player), detail: t(`demoPlayer.grenades.${event.kind}`) }
      default: return { title: '', detail: '' }
    }
  }, [match, t])
  const events = useMemo<ReplayEventRow[]>(() => match.events.flatMap((event, index) => {
    if (event.type === 'hurt' || event.type === 'blind' || event.t > playback.duration) return []
    const round = match.rounds.findLast(round => round.start <= event.t)?.num
    const searchText = event.type === 'kill' ? 'kill kills death deaths' + (event.headshot ? ' headshot headshots hs' : '')
      : event.type === 'bomb' ? 'bomb bombs ' + ({ planted: 'plant plants planted', begin_plant: 'plant started',
        defused: 'defuse defuses defused', begin_defuse: 'defuse started', exploded: 'explosion exploded', dropped: 'dropped', pickup: 'pickup picked up' }[event.action])
      : event.type === 'round_start' || event.type === 'round_end' || event.type === 'freeze_end' ? 'round rounds ' + event.type.replaceAll('_', ' ')
      : event.type === 'grenade' ? 'grenade grenades ' + event.kind : event.type
    const playerId = event.type === 'kill' ? event.killer : event.type === 'bomb' || event.type === 'grenade' ? event.player : undefined
    return [{ id: String(index), time: event.t, tick: event.tick, round, searchText, playerId, ...describe(event),
      ...(event.type === 'kill' ? { weapon: event.weapon, headshot: event.headshot } : {}),
      ...(event.type === 'bomb' ? { equipment: event.action === 'exploded' ? 'explosion' : 'c4' } : event.type === 'grenade' ? { equipment: event.kind } : {}) }]
  }), [match, describe, playback.duration])
  const feed = match.events.flatMap((event, index): SpectatorFeedEvent[] => {
    if (event.t > time || time - event.t > 4.5) return []
    if (match.rounds.some(round => round.start > event.t && round.start <= time)) return []
    const teamOf = (id: number | undefined) => replayTeam(id === undefined ? undefined : match.players[id], roster)
    if (event.type === 'kill') return [{ id: String(index), kind: 'kill', team: teamOf(event.killer),
      player: event.killer === undefined ? t('demoPlayer.unknownPlayer') : match.players[event.killer]?.name ?? t('demoPlayer.unknownPlayer'),
      detail: event.weapon, weapon: event.weapon, headshot: event.headshot,
      target: match.players[event.victim]?.name, targetTeam: teamOf(event.victim) }]
    if (event.type === 'bomb' && (event.action === 'planted' || event.action === 'defused')) return [{
      id: String(index), kind: event.action === 'planted' ? 'plant' : 'defuse', team: teamOf(event.player),
      player: event.player === undefined ? t('demoPlayer.unknownPlayer') : match.players[event.player]?.name ?? t('demoPlayer.unknownPlayer'),
      detail: describe(event).detail,
    }]
    if (event.type === 'round_end' && (event.winner === 2 || event.winner === 3)) {
      const team = roundWinnerTeam(match, roster, event.t, event.winner)
      return [{ id: String(index), kind: 'round', team, player: team === 'unknown' ? describe(event).detail : team, detail: t('demoPlayer.roundWon') }]
    }
    return []
  }).slice(-3)
  const seek = useCallback((time: number) => { playback.seek(time); updateTime(playback.time) }, [playback, updateTime])
  const seekEvent = useCallback((event: ReplayEventRow) => {
    if (event.playerId !== undefined && match.players[event.playerId]) {
      playback.selectPlayer()
      setSelected(event.playerId)
      setCameraMode('Eyes')
    }
    seek(Math.max(0, event.time - 3))
  }, [match.players, playback, seek])
  const roundIndex = match.rounds.findLastIndex(round => round.start <= time)
  const currentRound = match.rounds[roundIndex]
  const previous = currentRound && time > currentRound.start + 1 ? currentRound.start : match.rounds[roundIndex - 1]?.start
  const followingRound = match.rounds[roundIndex + 1]?.start
  const next = followingRound !== undefined && followingRound <= playback.duration ? followingRound : undefined
  const objective = ready && cameraMode === 'Eyes' && selected >= 0 ? replayObjectiveAt(match, time, selected) : undefined

  return <>
    <div ref={frame} className={cn('flex min-h-0 min-w-0 flex-col bg-background',
      fullscreen ? 'fixed inset-0 z-50 h-dvh w-full justify-center overflow-hidden overscroll-none' : 'gap-4',
      controlsHidden && 'cursor-none')}>
      <SpectatorViewport fullscreen={fullscreen} onChoose={onChoose} message={message} error={failed} overlay={<>
        <SpectatorEventFeed events={feed} objective={objective} />
        {objective?.defuse && <ReplayDefuseProgress defuse={objective.defuse} />}
      </>}>
        {!world && !failed && <ReplayAssetProgress value={assetProgress} />}
        {world && <Suspense fallback={<ReplayAssetProgress value={assetDownloadPercent} />}>
          <ReplayCanvas match={match} world={world} playback={playback} selected={selected} cameraMode={cameraMode} autoSwitch={autoSwitch}
            onTime={updateTime} onReady={setReady} onSelectPlayer={setSelected} />
        </Suspense>}
      </SpectatorViewport>
      <div className={cn('shrink-0', fullscreen && [
        'absolute inset-x-0 bottom-0 z-10 max-h-full overflow-y-auto overscroll-contain p-2 sm:p-4 motion-safe:transition-opacity',
        'pb-[max(0.5rem,env(safe-area-inset-bottom))] pl-[max(0.5rem,env(safe-area-inset-left))] pr-[max(0.5rem,env(safe-area-inset-right))]',
        controlsHidden && 'pointer-events-none opacity-0',
      ])}>
        <PlaybackControls playlist={playlist} duration={playback.duration} time={time} playing={playing} speed={speed} disabled={!ready}
          autoSwitch={autoSwitch} onAutoSwitch={() => setAutoSwitch(value => !value)}
          cameraMode={cameraMode} onCameraMode={selected >= 0 ? setCameraMode : undefined}
          previousDisabled={previous === undefined} nextDisabled={next === undefined} onSeek={seek}
          onToggle={() => { playback.toggle(); updateTime(playback.time) }}
          onPrevious={() => { if (previous !== undefined) seek(previous) }} onNext={() => { if (next !== undefined) seek(next) }}
          onSpeed={() => { const speeds = [0.25, 0.5, 1, 1.5, 2, 4]; playback.setSpeed(speeds[(speeds.indexOf(speed) + 1) % speeds.length]); setSpeed(playback.speed) }}
          onFullscreen={toggleFullscreen} />
      </div>
    </div>
    <SpectatorSidebar tournamentName={tournamentName} mapName={mapName} score={score} alphaSide={alphaSide}
      players={players} events={events} selectedPlayerId={selected} onSelectPlayer={id => { playback.selectPlayer(); setSelected(id); if (cameraMode === 'Free') setCameraMode('Eyes') }} onSelectEvent={seekEvent} onChoose={onChoose} teamSizes={teamSizes} />
  </>
}
