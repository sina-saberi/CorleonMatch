import { useEffect, useState } from 'react'
import { getDownloadTournamentReplayUrl, getDownloadTournamentReplayQueryKey, useDownloadTournamentReplay } from '@/api/generated/tournament-replays/tournament-replays'
import { useSession } from '@/features/auth/auth-queries'
import { cachedBinaryFile, forgetBinaryFile } from '@/lib/binary-file-cache'
import type { TournamentReplay } from '@/api/generated/models'
import type { AssetMessage, World } from './engine/assets'
import type { Match, ParseMessage } from './engine/replay'

export function useTournamentReplay(tournamentId: string, replay: TournamentReplay) {
  const { user } = useSession()
  const userId = user?.id ?? ''
  const url = getDownloadTournamentReplayUrl(tournamentId, replay.captureId)
  const download = useDownloadTournamentReplay<Blob, Error>(tournamentId, replay.captureId, {
    query: { enabled: !!userId, queryKey: [...getDownloadTournamentReplayQueryKey(tournamentId, replay.captureId), userId, replay.sha256],
      queryFn: ({ signal }) => cachedBinaryFile(url, { userId, signal }),
      retry: false, gcTime: 0, staleTime: Infinity, refetchOnWindowFocus: false, refetchOnReconnect: false },
  })
  const [match, setMatch] = useState<Match>()
  const [world, setWorld] = useState<World>()
  const [progress, setProgress] = useState<number | undefined>(0)
  const [assetProgress, setAssetProgress] = useState(0)
  const [failure, setFailure] = useState<'parseFailed' | 'assetsFailed' | 'integrityFailed'>()

  useEffect(() => {
    if (!download.data) return
    let active = true
    let worker: Worker | undefined
    // Validate the bytes from the authenticated endpoint before passing them to the parser.
    async function parse(blob: Blob) {
      try {
        if (blob.size !== Number(replay.bytes)) { await forgetBinaryFile(url, userId); if (active) setFailure('integrityFailed'); return }
        const bytes = await blob.arrayBuffer()
        const digest = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes))
        const hash = Array.from(digest, value => value.toString(16).padStart(2, '0')).join('')
        if (!active) return
        if (hash !== replay.sha256.toLowerCase()) { await forgetBinaryFile(url, userId); if (active) setFailure('integrityFailed'); return }
        worker = new Worker(new URL('./engine/demo.worker.ts', import.meta.url), { type: 'module' })
        worker.onmessage = ({ data }: MessageEvent<ParseMessage>) => {
          if (!active) return
          if ('progress' in data) return setProgress(data.progress)
          worker?.terminate()
          setProgress(undefined)
          if ('error' in data) setFailure('parseFailed')
          else setMatch(data.match)
        }
        worker.onerror = () => {
          if (!active) return
          worker?.terminate()
          setProgress(undefined)
          setFailure('parseFailed')
        }
        worker.postMessage(new File([blob], replay.captureId + '.dem'))
      } catch {
        if (active) { setProgress(undefined); setFailure('parseFailed') }
      }
    }
    void parse(download.data)
    return () => { active = false; worker?.terminate() }
  }, [download.data, replay.bytes, replay.captureId, replay.sha256, url, userId])

  useEffect(() => {
    if (!match) return
    let active = true
    let worker: Worker | undefined
    try {
      worker = new Worker(new URL('./engine/assets.worker.ts', import.meta.url), { type: 'module' })
      worker.onmessage = ({ data }: MessageEvent<AssetMessage>) => {
        if (!active) return
        if ('progress' in data) return setAssetProgress(data.progress)
        worker?.terminate()
        if ('error' in data) setFailure('assetsFailed')
        else setWorld(data.world)
      }
      worker.onerror = () => {
        if (!active) return
        worker?.terminate()
        setFailure('assetsFailed')
      }
      worker.postMessage({ tournamentId, userId, info: match.info })
    } catch {
      // Worker construction can fail before the external worker can report an error.
      // oxlint-disable-next-line react/set-state-in-effect
      setFailure('assetsFailed')
    }
    return () => { active = false; worker?.terminate() }
  }, [match, tournamentId, userId])

  return { match, world, progress, assetProgress, failure, download }
}
