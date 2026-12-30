import { useQueryClient } from '@tanstack/react-query'
import {
  getListReplayAssetsQueryKey,
  getReplayAssetUpload,
  storeReplayAssetChunk,
} from '@/api/generated/replay-assets/replay-assets'
import { getGetStorageFilesQueryKey, getGetStorageUsageQueryKey } from '@/api/generated/monitoring/monitoring'
import { useResumableUpload } from './use-resumable-upload'

export function useReplayAssetUpload() {
  const queryClient = useQueryClient()
  return useResumableUpload({ progress: getReplayAssetUpload, store: storeReplayAssetChunk }, () => {
    void queryClient.invalidateQueries({ queryKey: getListReplayAssetsQueryKey() })
    void queryClient.invalidateQueries({ queryKey: getGetStorageUsageQueryKey() })
    void queryClient.invalidateQueries({ queryKey: getGetStorageFilesQueryKey() })
  })
}
