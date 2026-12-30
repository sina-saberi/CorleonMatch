import { create } from 'zustand'
import moment from 'moment'
import { plainSummary, type PulseSummary } from './pulse-summary'

// Presentation-only models and fixtures. Replace with generated contracts when Pulse APIs exist.
export type PulseType = 'announcement' | 'poll'
export type PulseStatus = 'draft' | 'scheduled' | 'live' | 'closed' | 'archived'
export type PulseAnswer = { id: string; text: string }
export type PulsePreview = {
  id: string
  title: string
  summary: PulseSummary
  type: PulseType
  status: PulseStatus
  website: boolean
  telegram: boolean
  date: string
  time: string
  views: number | null
  votes: number | null
  answers: PulseAnswer[]
  autoOpen?: boolean
}

const samples: PulsePreview[] = ([
  { id: 'sample-update', title: 'A closer look at your match', summary: 'Explore match reports, player statistics and round-by-round replays after your next tournament.', type: 'announcement', status: 'live', website: true, telegram: true, date: '2026-12-29', time: '09:00:00', views: 148, votes: null, answers: [], autoOpen: true },
  { id: 'sample-poll', title: 'Would you play Corleon Match from home?', summary: 'Have your say on playing outside the work network.', type: 'poll', status: 'live', website: true, telegram: true, date: '2026-12-28', time: '12:00:00', views: null, votes: 42, answers: [
    { id: 'home-yes', text: 'Yes, definitely.' },
    { id: 'home-maybe', text: 'Maybe, depending on the requirements.' },
    { id: 'home-no', text: 'No, I prefer playing from work.' },
  ] },
  { id: 'sample-maintenance', title: 'Scheduled maintenance', summary: 'A short maintenance window to prepare for the next tournament.', type: 'announcement', status: 'scheduled', website: true, telegram: false, date: '2027-01-03', time: '06:00:00', views: null, votes: null, answers: [] },
  { id: 'sample-draft', title: 'Choose our next community event', summary: 'Help shape the next event for the Corleon community.', type: 'poll', status: 'draft', website: true, telegram: false, date: '2026-12-27', time: '15:00:00', views: null, votes: null, answers: [
    { id: 'event-tournament', text: 'Team tournament' },
    { id: 'event-deathmatch', text: 'Deathmatch evening' },
  ] },
  { id: 'sample-archive', title: 'Welcome to the winter tournament', summary: 'The winter tournament is complete. Thank you to every player who joined.', type: 'announcement', status: 'archived', website: true, telegram: true, date: '2026-12-20', time: '08:00:00', views: 216, votes: null, answers: [] },
] satisfies (Omit<PulsePreview, 'summary'> & { summary: string })[]).map(item => ({ ...item, summary: plainSummary(item.summary) }))

type DraftInput = Pick<PulsePreview, 'title' | 'summary' | 'type' | 'website' | 'telegram' | 'answers' | 'autoOpen'>
type PreviewState = {
  items: PulsePreview[]
  createDraft: (input: DraftInput) => string
  archive: (id: string) => void
  restore: (id: string) => void
  removeDraft: (id: string) => void
}

function draft(input: DraftInput): PulsePreview {
  const now = moment.utc()
  return { ...input, id: crypto.randomUUID(), status: 'draft', date: now.format('YYYY-MM-DD'), time: now.format('HH:mm:ss'), views: null, votes: null }
}

// Deliberately not persisted; no API calls, publication or Telegram delivery.
export const usePulsePreviewStore = create<PreviewState>(set => ({
  items: samples,
  createDraft: input => {
    const item = draft(input)
    set(state => ({ items: [item, ...state.items] }))
    return item.id
  },
  archive: id => set(state => ({ items: state.items.map(item => item.id === id ? { ...item, status: 'archived' } : item) })),
  restore: id => set(state => ({ items: state.items.map(item => item.id === id && item.status === 'archived' ? { ...draft(item), id } : item) })),
  removeDraft: id => set(state => ({ items: state.items.filter(item => item.id !== id || item.status !== 'draft') })),
}))
