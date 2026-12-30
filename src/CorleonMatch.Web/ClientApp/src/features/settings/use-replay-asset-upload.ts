import { useEffect, useRef, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { createSHA256 } from 'hash-wasm'
import {
  getListReplayAssetsQueryKey,
  getReplayAssetUpload,
  storeReplayAssetChunk,
} from '@/api/generated/replay-assets/replay-assets'
import { getGetStorageFilesQueryKey, getGetStorageUsageQueryKey } from '@/api/generated/monitoring/monitoring'
import { ApiError } from '@/lib/api'

async function retryConnection<T>(request: () => Promise<T>, signal: AbortSignal): Promise<T> {
  const delays = [1000, 2000, 4000]
  for (const delay of delays) {
    try {
      return await request()
    } catch (error) {
      signal.throwIfAborted()
      const transient = error instanceof TypeError ||
        (error instanceof ApiError && (error.status === 408 || error.status === 429 || error.status >= 500))
      if (!transient) throw error
      await new Promise(resolve => setTimeout(resolve, delay))
      signal.throwIfAborted()
    }
  }
  return request()
}

export function useReplayAssetUpload() {
  const queryClient = useQueryClient()
  const controller = useRef<AbortController | null>(null)
  const checksums = useRef(new WeakMap<File, string>())
  const [fraction, setFraction] = useState<number | null>(null)
  useEffect(() => () => controller.current?.abort(), [])

  const upload = useMutation({
    networkMode: 'always',
    retry: false,
    mutationFn: async ({ file, name, chunkBytes }: { file: File; name: string; chunkBytes: number }) => {
      controller.current?.abort()
      const { signal } = controller.current = new AbortController()
      setFraction(null)

      let sha256 = checksums.current.get(file)
      if (!sha256) {
        const hash = await createSHA256()
        for (let offset = 0; offset < file.size; offset += chunkBytes) {
          signal.throwIfAborted()
          hash.update(new Uint8Array(await file.slice(offset, offset + chunkBytes).arrayBuffer()))
        }
        sha256 = hash.digest()
        checksums.current.set(file, sha256)
      }

      let progress = await retryConnection(() => getReplayAssetUpload(name, sha256, { bytes: file.size }, { signal }), signal)
      setFraction(Number(progress.receivedBytes) / file.size)
      while (!progress.complete) {
        const offset = Number(progress.receivedBytes)
        if (!Number.isSafeInteger(offset) || offset < 0 || offset >= file.size || offset % chunkBytes !== 0)
          throw new Error('Invalid upload offset.')

        const part = file.slice(offset, offset + chunkBytes)
        progress = await retryConnection(() => storeReplayAssetChunk(name, sha256, {
          bytes: file.size,
          offset,
          file: part,
        }, { signal }), signal)
        if (!progress.complete && Number(progress.receivedBytes) === offset)
          throw new Error('Upload did not advance.')
        setFraction(Number(progress.receivedBytes) / file.size)
      }
    },
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: getListReplayAssetsQueryKey() })
      void queryClient.invalidateQueries({ queryKey: getGetStorageUsageQueryKey() })
      void queryClient.invalidateQueries({ queryKey: getGetStorageFilesQueryKey() })
    },
  })
  return { upload, fraction }
}
