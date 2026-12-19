import { useQueryClient } from '@tanstack/react-query'
import { getGetPlayerProfileQueryKey, useCreatePlayer, useDeletePlayer, useResetPlayerPassword, useUpdatePlayer } from '@/api/generated/players/players'
import { getGetTournamentPlayerCatalogQueryKey } from '@/api/generated/tournament-administration/tournament-administration'
import { getGetCurrentUserQueryKey } from '@/api/generated/authentication/authentication'
import { ApiError } from '@/lib/api'

export function useCreateAccount() {
  const cache=useQueryClient()
  return useCreatePlayer<ApiError>({mutation:{gcTime:0,retry:false,onSuccess:()=>cache.invalidateQueries({queryKey:getGetTournamentPlayerCatalogQueryKey()})}})
}

export function useUpdateAccount(self:boolean) {
  const cache=useQueryClient()
  return useUpdatePlayer<ApiError>({mutation:{retry:false,onSuccess:async(_,variables)=>{
    await Promise.all([
      cache.invalidateQueries({queryKey:getGetPlayerProfileQueryKey(variables.id)}),
      cache.invalidateQueries({queryKey:getGetTournamentPlayerCatalogQueryKey()}),
      ...(self?[cache.invalidateQueries({queryKey:getGetCurrentUserQueryKey()})]:[]),
    ])
  }}})
}

export function useResetAccountPassword() {
  return useResetPlayerPassword<ApiError>({mutation:{gcTime:0,retry:false}})
}

export function useDeleteAccount() {
  const cache=useQueryClient()
  return useDeletePlayer<ApiError>({mutation:{retry:false,onSuccess:async(_,variables)=>{
    cache.removeQueries({queryKey:getGetPlayerProfileQueryKey(variables.id)})
    await cache.invalidateQueries({queryKey:getGetTournamentPlayerCatalogQueryKey()})
  }}})
}
