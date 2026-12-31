import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { GetPulseAdminCatalogParams, PulseEditor } from '@/api/generated/models'
import { createPulse, deletePulse, updatePulse, useGetPulseAdmin, useGetPulseAdminCatalog } from '@/api/generated/pulse-administration/pulse-administration'
import { archivePulse, closePulse, publishPulse, restorePulse, retryPulseTelegram } from '@/api/generated/pulse-operations/pulse-operations'
import { getGetPulseInboxQueryKey, useGetPulse, useGetPulseInbox, votePulse } from '@/api/generated/pulse-audience/pulse-audience'
import { markAllPulsesRead, observePulse } from '@/api/generated/pulse-read-state/pulse-read-state'
import { pulseItem, type PulseItem } from './pulse-data'

export function usePulseInvalidation() {
  const client = useQueryClient()
  return () => client.invalidateQueries({ predicate: query => typeof query.queryKey[0] === 'string' && query.queryKey[0].startsWith('/api/pulse') })
}
export function usePulseCatalog(params: GetPulseAdminCatalogParams) {
  return useGetPulseAdminCatalog(params, { query: { select: data => ({ ...data, items: data.items.map(pulseItem) }), refetchInterval: 30_000 } })
}
export function usePulseDetail(id: string) { return useGetPulseAdmin(id, { query: { enabled: !!id, select: pulseItem, refetchInterval: 30_000 } }) }
export function usePulseUserDetail(id: string | null) { return useGetPulse(id ?? '', { query: { enabled: !!id, select: pulseItem } }) }
export function usePulseInbox(userId: string) {
  return useGetPulseInbox({ query: { queryKey: [...getGetPulseInboxQueryKey(), userId], refetchInterval: 15_000,
    select: data => ({ ...data, items: data.items.map(pulseItem), automatic: data.automatic.map(pulseItem) }) } })
}
export function useMarkAllPulsesRead() {
  const invalidate = usePulseInvalidation()
  return useMutation({ mutationFn: () => markAllPulsesRead(), retry: false, onSuccess: invalidate })
}
export function useSavePulseDraft(id?: string) {
  const invalidate = usePulseInvalidation()
  return useMutation({ mutationFn: async (data: PulseEditor) => pulseItem(await (id ? updatePulse(id, data) : createPulse(data))), onSuccess: invalidate })
}
export type PulseAction = 'archive' | 'restore' | 'close' | 'delete' | 'publish' | 'retry'
export function usePulseOperation() {
  const invalidate = usePulseInvalidation()
  return useMutation({ mutationFn: async ({ item, action, date, time, confirmUncertain }: { item: PulseItem; action: PulseAction; date?: string; time?: string; confirmUncertain?: boolean }) => {
    const version = { version: item.version }
    switch (action) {
      case 'archive': return archivePulse(item.id, version)
      case 'restore': return restorePulse(item.id, version)
      case 'close': return closePulse(item.id, version)
      case 'publish': return publishPulse(item.id, { ...version, date: date ?? null, time: time ?? null })
      case 'retry': return retryPulseTelegram(item.id, { confirmUncertain: confirmUncertain ?? false })
      case 'delete': return deletePulse(item.id, version)
    }
  }, onSuccess: invalidate })
}
export function usePulseAudienceAction() {
  const invalidate = usePulseInvalidation()
  return useMutation({ mutationFn: async ({ id, action, optionId }: { id: string; action: 'read' | 'dismiss' | 'vote'; optionId?: string }) => {
    if (action === 'vote') {
      if (!optionId) throw new Error('An answer is required')
      return pulseItem(await votePulse(id, { optionId }))
    }
    return pulseItem(await observePulse(id, { dismiss: action === 'dismiss' }))
  }, onSuccess: invalidate })
}
