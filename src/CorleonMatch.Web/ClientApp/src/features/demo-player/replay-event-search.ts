import type { ReplayEventRow } from './replay-model'

function normalize(value: string) {
  return value.normalize('NFKC').toLowerCase().replace(/ي/g, 'ی').replace(/ك/g, 'ک')
    .replace(/[۰-۹٠-٩]/g, digit => String(digit.charCodeAt(0) - (digit >= '۰' ? 0x06f0 : 0x0660)))
}

export function filterReplayEvents(events: ReplayEventRow[], query: string, roundLabel: string, tickLabel: string) {
  let search = normalize(query).trim()
  if (!search) return events
  // Keep a round number attached to its label rather than matching digits in a tick.
  const roundPattern = new RegExp(`(?:\\brounds?\\b|${normalize(roundLabel).replace(/[.*+?^${}()|[\]\\]/g, '\\$&')})\\s+(\\d+)`, 'gu')
  const rounds = [...search.matchAll(roundPattern)].map(match => Number(match[1]))
  search = search.replace(roundPattern, '')
  const terms = search.split(/\s+/u).filter(Boolean)
  return events.filter(event => {
    if (rounds.some(round => event.round !== round)) return false
    const text = normalize([event.title, event.detail, event.searchText, event.round,
      tickLabel, 'tick', event.tick].join(' '))
    return terms.every(term => text.includes(term))
  })
}
