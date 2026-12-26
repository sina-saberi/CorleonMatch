export type TeamAssignments = [string[], string[]]
export function initialTeams(players: string[]): TeamAssignments {
  return [players.filter((_, i) => i % 2 === 0), players.filter((_, i) => i % 2 === 1)]
}

export function ratingsForBalance(players: string[], recordedRatings: ReadonlyMap<string, number>) {
  const rosterRatings = players.flatMap(id => {
    const rating = recordedRatings.get(id)
    return rating !== undefined && Number.isFinite(rating) ? [rating] : []
  })
  const availableRatings = rosterRatings.length ? rosterRatings : [...recordedRatings.values()].filter(Number.isFinite)
  const average = availableRatings.length
    ? availableRatings.reduce((sum, rating) => sum + rating, 0) / availableRatings.length
    : 1
  const ratings = new Map(players.map(id => {
    const rating = recordedRatings.get(id)
    return [id, rating !== undefined && Number.isFinite(rating) ? rating : average] as const
  }))
  return { ratings, estimated: rosterRatings.length !== players.length }
}

// Meet in the middle keeps exact equal-size balancing bounded for the 32-slot roster.
export function balanceTeams(players: string[], ratings?: ReadonlyMap<string, number>): TeamAssignments {
  if (!ratings) return initialTeams(players)
  if (players.length > 32 || new Set(players).size !== players.length || players.some(id => !Number.isFinite(ratings.get(id))))
    throw new Error('Complete ratings and a valid roster are required.')
  const ids = [...players].sort()
  const middle = Math.floor(ids.length / 2), size = Math.ceil(ids.length / 2)
  type Subset = { mask: number; sum: number; size: number }
  function subsets(part: string[]): Subset[] {
    const result: Subset[] = [{ mask: 0, sum: 0, size: 0 }]
    for (let i=0; i<part.length; i++) {
      const length = result.length
      for (let j=0; j<length; j++) result.push({ mask: result[j].mask | (1 << i), sum: result[j].sum + ratings!.get(part[i])!, size: result[j].size + 1 })
    }
    return result
  }
  const left = subsets(ids.slice(0,middle)), right = subsets(ids.slice(middle))
  const groups = Array.from({ length: size+1 }, (_, count) => right.filter(s => s.size === count).sort((a,b) => a.sum-b.sum || a.mask-b.mask))
  const total = ids.reduce((sum,id) => sum + ratings.get(id)!,0)
  let best: [number,number] = [0,0], difference = Infinity
  for (const a of left) {
    const group = groups[size-a.size] ?? []
    let low=0, high=group.length
    while(low<high) { const mid=(low+high)>>>1; if(group[mid].sum < total/2-a.sum)low=mid+1; else high=mid }
    for(const b of [group[low-1],group[low]]) if(b) {
      const delta=Math.abs(total-2*(a.sum+b.sum))
      if(delta<difference) { difference=delta;best=[a.mask,b.mask] }
    }
  }
  const first=ids.filter((_,i) => i<middle ? (best[0] & (1<<i)) !== 0 : (best[1] & (1<<(i-middle))) !== 0)
  const chosen=new Set(first)
  return [first,ids.filter(id=>!chosen.has(id))]
}

export function swapPlayers(teams: TeamAssignments, first: string, second: string): TeamAssignments {
  if (first === second || !teams.flat().includes(first) || !teams.flat().includes(second)) return teams
  return [teams[0].map(id=>id===first?second:id===second?first:id),teams[1].map(id=>id===first?second:id===second?first:id)]
}
