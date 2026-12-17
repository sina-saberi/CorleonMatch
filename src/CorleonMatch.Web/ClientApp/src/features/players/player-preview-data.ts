// Empty until a real player data source is bound. Never bootstrap fictional player accounts.
export const previewPlayers: { id: string; name: string; rating: number }[] = []

export function previewPlayerId(name: string) {
  return previewPlayers.find(player => player.name === name)?.id ?? name
}
