import { useQueryClient } from '@tanstack/react-query'
import { getGetCurrentUserQueryKey, useGetCurrentUser, useLogin, useLogout } from '@/api/generated/authentication/authentication'
import { ApiError } from '@/lib/api'
import { clearBinaryFileCache } from '@/lib/binary-file-cache'

export function useSession() {
  const query = useGetCurrentUser<Awaited<ReturnType<typeof import('@/api/generated/authentication/authentication').getCurrentUser>>, ApiError>({
    query: { retry: false },
  })
  const anonymous = query.error instanceof ApiError && query.error.status === 401
  return {
    user: anonymous ? undefined : query.data,
    loading: query.isPending,
    error: query.isError && !anonymous,
    refresh: query.refetch,
  }
}

export function useSignIn() {
  const client = useQueryClient()
  return useLogin<ApiError>({
    mutation: {
      gcTime: 0,
      onSuccess: async () => {
        await client.cancelQueries()
        await clearBinaryFileCache()
        client.removeQueries({ predicate: query => query.queryKey[0] !== getGetCurrentUserQueryKey()[0] })
        await client.invalidateQueries({ queryKey: getGetCurrentUserQueryKey() })
      },
    },
  })
}

export function useSignOut() {
  const client = useQueryClient()
  async function clearSession() {
    await client.cancelQueries()
    await clearBinaryFileCache()
    client.removeQueries({ predicate: query => query.queryKey[0] !== getGetCurrentUserQueryKey()[0] })
    await client.invalidateQueries({ queryKey: getGetCurrentUserQueryKey() })
  }
  return useLogout<ApiError>({
    mutation: {
      gcTime: 0,
      onSuccess: clearSession,
      onError: async error => {
        if (error instanceof ApiError && error.status === 401) await clearSession()
      },
    },
  })
}
