import { ContentState } from '@/components/organisms/content-state'
import { PlayerIdentity } from '@/components/molecules/player-identity'

export interface DuelMatrixPlayer {
  id: string
  name: string
}

export interface DuelMatrixPair {
  attackerUserId: string
  victimUserId: string
  kills: number
  openingKills: number
}

export interface DuelMatrixProps {
  rows: readonly DuelMatrixPlayer[]
  columns: readonly DuelMatrixPlayer[]
  pairs: readonly DuelMatrixPair[]
  status: string
  opponents?: readonly { playerId: string; opponentId: string }[]
  mode?: 'kills' | 'openingKills'
  labels: { player: string; caption: string; unavailable: string; empty: string }
}

/** Displays directional duel totals independently of API models and report queries. */
export function DuelMatrix({ rows, columns, pairs, status, opponents, mode = 'kills', labels }: DuelMatrixProps) {
  if (status !== 'Complete' || !rows.length || !columns.length) {
    return <ContentState mode={status === 'PendingAnalysis' ? 'loading' : 'empty'} message={status !== 'Complete' ? labels.unavailable : labels.empty} />
  }

  const totals = new Map<string, Map<string, number>>()
  for (const pair of pairs) {
    const opponents = totals.get(pair.attackerUserId) ?? new Map<string, number>()
    opponents.set(pair.victimUserId, (opponents.get(pair.victimUserId) ?? 0) + pair[mode])
    totals.set(pair.attackerUserId, opponents)
  }
  const eligible = new Map<string, Set<string>>()
  for (const pair of opponents ?? []) {
    const ids = eligible.get(pair.playerId) ?? new Set<string>()
    ids.add(pair.opponentId)
    eligible.set(pair.playerId, ids)
  }
  const count = (attacker: string, victim: string) => totals.get(attacker)?.get(victim) ?? 0

  return (
    <div className="w-full min-w-0">
      <p className="pb-3 text-start text-xs text-muted-foreground">{labels.caption}</p>
      <div className="w-full min-w-0 overflow-x-auto [scrollbar-width:thin]">
      <table className="w-full border-separate border-spacing-1 text-sm">
        <caption className="sr-only">{labels.caption}</caption>
        <thead>
          <tr className="border-b">
            <th scope="col" className="sticky start-0 z-20 bg-card"><span className="sr-only">{labels.player}</span></th>
            {columns.map(player => <th key={player.id} scope="col" className="min-w-28 rounded-lg bg-muted/40 p-2 text-center"><PlayerIdentity name={player.name} playerId={player.id} className="mx-auto max-w-36"/></th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map(player => (
            <tr key={player.id} className="border-b">
              <th scope="row" className="sticky start-0 z-20 min-w-36 bg-card p-0 text-center font-medium"><div className="flex min-h-14 items-center justify-center rounded-lg bg-muted/40 p-2"><PlayerIdentity name={player.name} playerId={player.id} className="mx-auto max-w-36"/></div></th>
              {columns.map(opponent => {
                const faced = player.id !== opponent.id && (opponents == null ||
                  eligible.get(player.id)?.has(opponent.id) || eligible.get(opponent.id)?.has(player.id))
                const kills = count(player.id, opponent.id)
                const deaths = count(opponent.id, player.id)
                return (
                  <td key={opponent.id} className="p-0 text-center">
                    <div dir="ltr" className={`relative flex min-h-14 min-w-24 items-center justify-center gap-1.5 overflow-hidden rounded-lg border px-3 py-2 tabular-nums transition-colors ${!faced ? 'border-transparent bg-muted/20 text-muted-foreground/50' : kills > deaths ? 'border-emerald-500/20 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400' : kills < deaths ? 'border-rose-500/20 bg-rose-500/10 text-rose-600 dark:text-rose-400' : 'border-border bg-muted/40 text-muted-foreground'}`}>
                      {faced ? <><strong className="text-base font-semibold">{kills}</strong><span className="text-xs opacity-50">/</span><span className="text-sm">{deaths}</span></> : '—'}
                      {faced && kills + deaths > 0 && <div aria-hidden="true" className="absolute inset-x-2 bottom-1.5 flex h-0.5 overflow-hidden rounded-full bg-rose-500/50"><div className="h-full bg-emerald-500" style={{ width: `${100 * kills / (kills + deaths)}%` }}/></div>}
                    </div>
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
      </div>
    </div>
  )
}
