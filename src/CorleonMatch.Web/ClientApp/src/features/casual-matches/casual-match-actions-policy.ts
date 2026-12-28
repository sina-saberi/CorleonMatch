import type { CasualMatchDetail } from '@/api/generated/models'

export type CasualMatchAction = 'archive' | 'abort'

export function canApplyCasualMatchAction(match: Pick<CasualMatchDetail, 'canManage' | 'archived' | 'status'>, action: CasualMatchAction) {
  if (!match.canManage || match.archived) return false
  return action === 'abort' ? match.status === 'Ongoing'
    : ['Upcoming', 'Completed', 'Aborted', 'Cancelled'].includes(match.status)
}
