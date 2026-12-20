import { useCallback } from 'react'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import type { PlayerCatalogItem } from '@/api/generated/models'

type PlayerAvatarImageProps = { playerId: string; name: string; src?: string; className?: string }

// The authenticated layout loads this shared catalog once. Rows observe the
// same cache; they never fetch complete player profiles or a catalog per row.
export function PlayerAvatarImage({ playerId, name, src, className }: PlayerAvatarImageProps) {
  const select = useCallback((players: PlayerCatalogItem[]) => players.find(p => p.id === playerId)?.avatarUrl ?? undefined, [playerId])
  const avatars = useGetTournamentPlayerCatalog({ query: { enabled: false, select } })
  return <PlayerAvatar name={name} src={src ?? avatars.data} className={className} />
}
