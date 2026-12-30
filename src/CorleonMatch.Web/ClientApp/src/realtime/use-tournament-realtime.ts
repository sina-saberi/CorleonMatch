import { livePlayersKey, type LivePlayerSnapshot } from './live-player-state'
import { refreshSessionVisibility } from '@/features/tournaments/session-visibility'
import { useEffect, useRef } from 'react'
import { HttpError, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import { getGetCurrentUserQueryKey } from '@/api/generated/authentication/authentication'
import { getGetAgentTournamentQueryKey, getGetAgentTournamentsQueryKey } from '@/api/generated/agent-tournament/agent-tournament'
import { getGetTournamentCatalogQueryKey, getGetTournamentPlayerCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetCasualMatchQueryKey } from '@/api/generated/casual-matches/casual-matches'
import { getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'
import { realtime, type TournamentChange } from './realtime-contract.generated'

export function useTournamentRealtime(userKey: string | undefined, pathname: string) {
  const queryClient = useQueryClient()
  const selected = pathname.match(/^\/(?:tournaments|matches)\/([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})(?:\/|$)/i)?.[1] ?? null
  const requested = useRef<string | null>(null)
  const resubscribe = useRef<() => void>(() => undefined)

  useEffect(() => {
    if (!userKey) return
    const connection = new HubConnectionBuilder().withUrl(realtime.TournamentsHubPath).withAutomaticReconnect().build()
    let disposed = false
    let reconnecting = false
    let retry: ReturnType<typeof setTimeout> | undefined
    let heartbeat: ReturnType<typeof setInterval> | undefined
    let subscription = Promise.resolve()
    let expiry: ReturnType<typeof setTimeout> | undefined
    const clearLive = () => {
      clearTimeout(expiry)
      queryClient.setQueriesData({ queryKey: ['live-players'] }, null)
    }

    const catalog = (cancelRefetch = true) => Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetTournamentCatalogQueryKey() }, { cancelRefetch }),
      queryClient.invalidateQueries({ queryKey: getGetAgentTournamentsQueryKey() }, { cancelRefetch }),
      queryClient.invalidateQueries({ queryKey: getGetTournamentPlayerCatalogQueryKey() }, { cancelRefetch }),
    ])
    const detail = ({ tournamentId }: TournamentChange, cancelRefetch = true) => Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAgentTournamentQueryKey(tournamentId) }, { cancelRefetch }),
      queryClient.invalidateQueries({ queryKey: getGetCasualMatchQueryKey(tournamentId) }, { cancelRefetch }),
      queryClient.invalidateQueries({ queryKey: getGetTournamentResultsQueryKey(tournamentId) }, { cancelRefetch }),
    ])
    const subscribe = () => {
      subscription = subscription.catch(() => undefined).then(async () => {
        if (disposed || connection.state !== HubConnectionState.Connected) return
        clearLive()
        const id = requested.current
        await connection.invoke<boolean>(realtime.Subscribe, id)
        if (!disposed && id) await detail({ tournamentId: id, operational: false }, false)
      })
      return subscription
    }
    const synchronize = async () => {
      await subscribe()
      if (!disposed) await catalog(false)
    }
    const retryStart = () => {
      if (disposed) return
      clearTimeout(retry)
      retry = setTimeout(() => void start(), 3000)
    }
    const start = async () => {
      if (disposed || connection.state !== HubConnectionState.Disconnected) return
      try {
        await connection.start()
        if (reconnecting && !disposed) await refreshSessionVisibility(queryClient)
        await synchronize()
      } catch (error) {
        if (disposed) return
        if (error instanceof HttpError && error.statusCode === 401) {
          await queryClient.invalidateQueries({ queryKey: getGetCurrentUserQueryKey() })
          return
        }
        if (connection.state === HubConnectionState.Disconnected) retryStart()
      }
    }
    connection.on(realtime.SessionVisibilityChanged, () => {
      if (!disposed) void refreshSessionVisibility(queryClient)
    })
    connection.on(realtime.CatalogChanged, () => { if (!disposed) void catalog() })
    connection.on(realtime.TournamentChanged, (change: TournamentChange) => { if (!disposed) void detail(change) })
    connection.on('LivePlayersChanged', (snapshot: LivePlayerSnapshot) => {
      if (disposed || snapshot.tournamentId.toLowerCase() !== requested.current?.toLowerCase()) return
      const key = livePlayersKey(snapshot.tournamentId)
      const previous = queryClient.getQueryData<LivePlayerSnapshot>(key)
      if (previous?.runId === snapshot.runId &&
        (previous.mapIndex > snapshot.mapIndex ||
          previous.mapIndex === snapshot.mapIndex && (previous.roundSerial > snapshot.roundSerial ||
            previous.roundSerial === snapshot.roundSerial && previous.snapshotTick >= snapshot.snapshotTick))) return
      clearTimeout(expiry)
      queryClient.setQueryData(key, snapshot)
      expiry = setTimeout(() => queryClient.setQueryData(key, null), 5000)
    })
    connection.onreconnecting(clearLive)
    connection.onreconnected(() => { void refreshSessionVisibility(queryClient); void synchronize().catch(() => undefined) })
    connection.onclose(() => { reconnecting = true; clearLive(); retryStart() })
    resubscribe.current = () => { void subscribe().catch(() => undefined) }
    heartbeat = setInterval(() => {
      if (connection.state === HubConnectionState.Connected)
        void connection.invoke(realtime.Heartbeat).catch(() => undefined)
    }, 30_000)
    void start()
    return () => {
      disposed = true
      clearLive()
      clearTimeout(retry)
      clearInterval(heartbeat)
      resubscribe.current = () => undefined
      void connection.stop()
    }
  }, [queryClient, userKey])

  useEffect(() => {
    requested.current = selected
    resubscribe.current()
  }, [selected])
}
