import type { JSONContent } from '@tiptap/react'

export type PulseSummary = JSONContent
export const summaryCharacterLimit = 2000

export function plainSummary(text = ''): PulseSummary {
  return { type: 'doc', content: [{ type: 'paragraph', content: text ? [{ type: 'text', text }] : [] }] }
}

export function summaryText(node: PulseSummary): string {
  if (node.type === 'text') return node.text ?? ''
  if (node.type === 'hardBreak') return '\n'
  const separator = ['doc', 'bulletList', 'orderedList', 'listItem'].includes(node.type ?? '') ? '\n' : ''
  return (node.content ?? []).map(summaryText).join(separator)
}

export function summaryLink(value: unknown): string | null {
  if (typeof value !== 'string' || !value.trim()) return null
  try {
    const url = new URL(value.trim())
    return ['https:', 'http:', 'mailto:'].includes(url.protocol) ? url.href : null
  } catch {
    return null
  }
}
