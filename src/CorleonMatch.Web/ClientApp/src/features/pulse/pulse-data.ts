import type { PulseView } from '@/api/generated/models'
import { plainSummary, type PulseSummary } from './pulse-summary'

export type PulseType = 'announcement' | 'poll'
export type PulseStatus = 'draft' | 'scheduled' | 'live' | 'closed' | 'archived'
export type PulseAnswer = PulseView['answers'][number]
export type PulseItem = Omit<PulseView, 'type' | 'status'> & { type: PulseType; status: PulseStatus; summary: PulseSummary }

function richNode(value: unknown, depth = 0): PulseSummary {
  if (!value || typeof value !== 'object' || !('type' in value) || typeof value.type !== 'string' || depth > 12) throw new Error('Invalid summary')
  const node: PulseSummary = { type: value.type }
  if ('text' in value && typeof value.text === 'string') node.text = value.text
  if ('content' in value && Array.isArray(value.content)) node.content = value.content.map(child => richNode(child, depth + 1))
  if ('marks' in value && Array.isArray(value.marks)) node.marks = value.marks.map(mark => {
    if (!mark || typeof mark !== 'object' || !('type' in mark) || typeof mark.type !== 'string') throw new Error('Invalid formatting')
    return { type: mark.type, ...('attrs' in mark && mark.attrs && typeof mark.attrs === 'object' && 'href' in mark.attrs && typeof mark.attrs.href === 'string' ? { attrs: { href: mark.attrs.href } } : {}) }
  })
  if ('attrs' in value && value.attrs && typeof value.attrs === 'object' && 'start' in value.attrs && typeof value.attrs.start === 'number') node.attrs = { start: value.attrs.start }
  return node
}

export function pulseItem(value: PulseView): PulseItem {
  if (value.type !== 'announcement' && value.type !== 'poll') throw new Error('Invalid Pulse type')
  if (!(['draft', 'scheduled', 'live', 'closed', 'archived'] as const).some(status => status === value.status)) throw new Error('Invalid Pulse status')
  const status: PulseStatus = value.status === 'draft' || value.status === 'scheduled' || value.status === 'closed' || value.status === 'archived' ? value.status : 'live'
  let summary = plainSummary(value.summaryText)
  try { const document: unknown = JSON.parse(value.summaryJson); summary = richNode(document) } catch { /* Preserve readable plain text if a historical document is unsupported. */ }
  return { ...value, type: value.type, status, summary }
}
