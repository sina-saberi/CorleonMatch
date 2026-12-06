export const previewPlayers = [
  { id: 'sina-corleon', name: 'sina corleon', rating: 2185 },
  { id: 'nightwolf', name: 'NightWolf', rating: 2070 },
  { id: '7reza', name: '7Reza', rating: 1985 },
  { id: 'dark', name: 'DarK', rating: 1860 },
  { id: 'v1per', name: 'V1per', rating: 1720 },
  { id: 'ghost', name: 'Ghost', rating: 1650 },
  { id: 'spectre', name: 'Spectre', rating: 1580 },
  { id: 'raven', name: 'Raven', rating: 1510 },
  { id: 'hunter', name: 'Hunter', rating: 1430 },
  { id: 'shadow', name: 'Shadow', rating: 1390 },
]

export function previewPlayerId(name: string) {
  return previewPlayers.find(player => player.name === name)?.id ?? name
}
