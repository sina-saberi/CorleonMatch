import { useEffect, useRef, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { createSHA256 } from 'hash-wasm'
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

type UploadInput = { file: File; name: string; chunkBytes: number }
type Progress = { receivedBytes: number | string; complete: boolean }
type Chunk = { bytes: number; offset: number; file: Blob }
type UploadApi = {
  progress: (name: string, hash: string, params: { bytes: number }, options: { signal: AbortSignal }) => Promise<Progress>
  store: (name: string, hash: string, chunk: Chunk, options: { signal: AbortSignal }) => Promise<Progress>
}

export function useResumableUpload(api: UploadApi, onSuccess: () => void) {
  const controller = useRef<AbortController | null>(null)
  const checksums = useRef(new WeakMap<File, string>())
  const [fraction, setFraction] = useState<number | null>(null)
  useEffect(() => () => controller.current?.abort(), [])

  const upload = useMutation({
    networkMode: 'always',
    retry: false,
    mutationFn: async ({ file, name, chunkBytes }: UploadInput) => {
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

      const readProgress = () => api.progress(name, sha256, { bytes: file.size }, { signal })
      let progress = await retryConnection(readProgress, signal)
      setFraction(Number(progress.receivedBytes) / file.size)
      while (!progress.complete) {
        const offset = Number(progress.receivedBytes)
        if (!Number.isSafeInteger(offset) || offset < 0 || offset >= file.size || offset % chunkBytes !== 0)
          throw new Error('Invalid upload offset.')

        const part = file.slice(offset, offset + chunkBytes)
        let retrying = false
        progress = await retryConnection(async () => {
          // A lost response can mean the server already stored the chunk or published the file.
          if (retrying) {
            const saved = await readProgress()
            if (saved.complete || Number(saved.receivedBytes) !== offset) return saved
          }
          retrying = true
          return api.store(name, sha256, { bytes: file.size, offset, file: part }, { signal })
        }, signal)
        if (!progress.complete && Number(progress.receivedBytes) === offset)
          throw new Error('Upload did not advance.')
        setFraction(Number(progress.receivedBytes) / file.size)
      }
    },
    onSuccess,
  })
  return { upload, fraction }
}
