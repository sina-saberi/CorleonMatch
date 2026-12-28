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

export function matchPhaseLabel(phase: string) {
  switch (phase) {
    case 'Starting': case 'Restarting': return 'operations.phaseStarting'
    case 'Prepared': return 'operations.phasePrepared'
    case 'Live': return 'operations.phaseLive'
    case 'Paused': return 'operations.phasePaused'
    case 'Resetting': return 'operations.phaseResetting'
    case 'MapComplete': return 'operations.phaseMapComplete'
    case 'Interrupted': return 'operations.phaseInterrupted'
    case 'Stopped': return 'operations.phaseStopped'
    case 'Completed': return 'operations.phaseCompleted'
    default: return 'casualMatches.unknown'
  }
}
