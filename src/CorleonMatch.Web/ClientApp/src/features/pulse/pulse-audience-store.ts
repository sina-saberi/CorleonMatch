import { create } from 'zustand'
import moment from 'moment'
import type { PulsePreview } from './pulse-preview-store'

export type PulseAudienceState = { seen?: boolean; dismissed?: boolean; answerId?: string }
export type PulseAudience = Readonly<Record<string, PulseAudienceState>>
export const emptyPulseAudience: PulseAudience = {}

export function publishedPulses(items: PulsePreview[], now = Date.now()): PulsePreview[] {
  return items.filter(item => {
    if (!item.website || (item.status !== 'live' && item.status !== 'closed')) return false
    const publication = moment.utc(`${item.date}T${item.time}Z`, moment.ISO_8601, true)
    return publication.isValid() && publication.valueOf() <= now
  }).sort((a, b) => `${b.date}T${b.time}`.localeCompare(`${a.date}T${a.time}`) || a.id.localeCompare(b.id))
}

export function automaticPulse(items: PulsePreview[], audience: PulseAudience): PulsePreview | undefined {
  return items.find(item => item.status === 'live' && item.autoOpen && !audience[item.id]?.seen && !audience[item.id]?.dismissed)
}

type AudienceStore = {
  users: Record<string, PulseAudience>
  activePulseIds: Record<string, string | null>
  openPulse: (userId: string, pulseId: string) => void
  dismiss: (userId: string, pulseId: string) => void
  selectAnswer: (userId: string, pulse: PulsePreview, answerId: string) => void
}

// Client preview only. Separate user keys prevent one account inheriting another's state.
// Server-backed read/dismissal/vote persistence will replace this session-only store.
export const usePulseAudienceStore = create<AudienceStore>(set => {
  const update = (userId: string, pulseId: string, patch: PulseAudienceState) => set(state => ({
    users: { ...state.users, [userId]: { ...state.users[userId], [pulseId]: { ...state.users[userId]?.[pulseId], ...patch } } },
  }))
  return {
    users: {},
    activePulseIds: {},
    openPulse: (userId, pulseId) => set(state => ({
      users: { ...state.users, [userId]: { ...state.users[userId], [pulseId]: { ...state.users[userId]?.[pulseId], seen: true } } },
      activePulseIds: { ...state.activePulseIds, [userId]: pulseId },
    })),
    dismiss: (userId, pulseId) => set(state => ({
      users: { ...state.users, [userId]: { ...state.users[userId], [pulseId]: { ...state.users[userId]?.[pulseId], seen: true, dismissed: true } } },
      activePulseIds: state.activePulseIds[userId] === pulseId ? { ...state.activePulseIds, [userId]: null } : state.activePulseIds,
    })),
    selectAnswer: (userId, pulse, answerId) => {
      if (pulse.type === 'poll' && pulse.status === 'live' && pulse.website && pulse.answers.some(answer => answer.id === answerId)) update(userId, pulse.id, { answerId })
    },
  }
})
