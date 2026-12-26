export const casualKind = 1
export const deathmatchKind = 2

export function matchKindLabel(kind: number) {
  return kind === deathmatchKind ? 'casualMatches.deathmatch' : 'casualMatches.casual'
}

export function matchStatusLabel(status: string) {
  switch (status) {
    case 'Upcoming': return 'casualMatches.upcoming'
    case 'Ongoing': return 'casualMatches.ongoing'
    case 'Completed': return 'casualMatches.completed'
    case 'Aborted': return 'casualMatches.aborted'
    case 'Cancelled': return 'casualMatches.cancelled'
    default: return 'casualMatches.unknown'
  }
}
