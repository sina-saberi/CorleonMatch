import type { DuelMatrixPair } from '@/components/organisms/duel-matrix'
import { withinReportPeriod } from '@/lib/date-time'
import type { HistoricalMapResult, PlayerCombatBreakdown, PlayerWeaponResult, WeaponAccuracyEvidence, RoundPurchaseEvidence, SpatialEvidence } from '@/api/generated/models'

export type ReportFilters = { period: 'thisMonth' | 'lastMonth' | 'allTime' | 'custom'; from: string; to: string; tournament: string; map: string; side: string }
export const defaultFilters: ReportFilters = { period: 'thisMonth', from: '', to: '', tournament: 'all', map: 'all', side: 'all' }
export type ReportPlayer = { id: string; name: string; avatar?: string }
export type ReportEntry = {
    player: ReportPlayer; team: string; wins: number; kills: number | null; deaths: number | null; rounds: number | null
    assists: number | null; headshots: number | null; damage: number | null; shots: number | null; hits: number | null
    survived: number | null; heDamage: number | null; streak: number | null; clutchWins: number | null; clutchAttempts: number | null
    bestClutch?: number | null; openingKills: number | null; openingDeaths: number | null; plants: number | null; rating: number | null; formulaVersion: string | null; mvp: number | null; change: number | null
    bombDefuses: number | null; friendlyFireDamage: number | null; tradeKills: number | null; flashThrows: number | null; purchaseSpending: number | null
    weapons: PlayerWeaponResult[] | null; breakdown: PlayerCombatBreakdown | null
    weaponAccuracy: WeaponAccuracyEvidence[] | null; roundPurchases: RoundPurchaseEvidence[] | null; locations: SpatialEvidence[] | null
}
export type ReportMatch = {
    id: string; date: string; tournament: string; tournamentName: string; map: string; alpha: number; bravo: number;
    tournamentCompleted: boolean | null; tournamentWinner: string | null; players: ReportEntry[]; duels?: DuelMatrixPair[] | null
}

const ratingFormula = 'corleon-rating-v1'
const numeric = (value: number | string | null | undefined): number | null => {
    if (value == null || (typeof value === 'string' && !value.trim())) return null
    const result = Number(value)
    return Number.isFinite(result) ? result : null
}
export const sumKnown = (values: (number | null)[]): number | null => values.length === 0 || values.some(v => v == null) ? null : values.reduce<number>((s, v) => s + v!, 0)
export const sumAvailable = (values: (number | null)[]): number | null => sumKnown(values.filter(v => v != null))
const maxKnown = (values: (number | null)[]): number | null => values.length === 0 || values.some(v => v == null) ? null : values.reduce<number>((max, v) => Math.max(max, v!), -Infinity)
export const reportRatio = (a: number | null, b: number | null) => a == null || b == null || b === 0 ? null : a / b
export const compareMetric = (a: string | number | null, b: string | number | null, asc: boolean) =>
    a == null ? b == null ? 0 : 1 : b == null ? -1 : (typeof a === 'string' ? a.localeCompare(String(b)) : a - Number(b)) * (asc ? 1 : -1)

export function reportMatches(rows: HistoricalMapResult[]): ReportMatch[] {
    const mapped = rows.map(({ tournamentId, tournamentName, evidenceReceivedDate, evidenceReceivedTime, tournamentCompleted, tournamentWinner, result: m }) => {
        const statistics = m.statistics
        const players: ReportEntry[] = m.players.filter(p => numeric(p.rounds) !== 0).map(p => {
            const advanced = statistics?.players.find(a => a.matchPlayerId === p.matchPlayerId)
            const accuracyKnown = statistics?.accuracyStatus === 'Complete' || statistics?.accuracyStatus === 'NoShots'
            const clutches = statistics?.orderedCombatComplete ? statistics.clutches.filter(c => c.matchPlayerId === p.matchPlayerId) : null
            const rounds = numeric(p.rounds)
            const formulaVersion = rounds != null && rounds > 0 && advanced?.formulaVersion === ratingFormula && statistics?.formulaVersion === ratingFormula ? ratingFormula : null
            return {
                player: { id: p.userId, name: p.name }, team: p.team,
                kills: numeric(p.kills), deaths: numeric(p.deaths), rounds,
                wins: Number(p.team === 'Alpha' ? Number(m.alphaScore) > Number(m.bravoScore) : Number(m.bravoScore) > Number(m.alphaScore)),
                assists: numeric(p.assists), headshots: numeric(p.headshots), damage: numeric(p.effectiveEnemyDamage),
                shots: accuracyKnown ? numeric(p.shots) : null, hits: accuracyKnown ? numeric(p.hits) : null,
                survived: numeric(advanced?.roundsSurvived), heDamage: numeric(advanced?.enemyHeDamage), streak: numeric(advanced?.longestStreak),
                bestClutch: clutches == null ? null : Math.max(0, ...clutches.filter(c => c.outcome === 'Won').map(c => Number(c.opponents))),
                openingKills: numeric(advanced?.openingKills), openingDeaths: numeric(advanced?.openingDeaths), clutchWins: clutches?.filter(c => c.outcome === 'Won').length ?? null, clutchAttempts: clutches?.length ?? null,
                plants: statistics?.plantsComplete ? statistics.plants.filter(plant => plant.matchPlayerId === p.matchPlayerId).length : null,
                bombDefuses: numeric(advanced?.bombDefuses), friendlyFireDamage: numeric(advanced?.friendlyFireDamage), tradeKills: numeric(advanced?.tradeKills),
                flashThrows: numeric(advanced?.flashThrows),
                purchaseSpending: numeric(advanced?.purchaseSpending),
                rating: formulaVersion ? numeric(advanced?.rating) : null, formulaVersion, mvp: null, change: null,
                weapons: p.combatBreakdown?.weapons ?? null, breakdown: p.combatBreakdown ?? null,
                weaponAccuracy: advanced?.weaponAccuracy ?? null, roundPurchases: advanced?.roundPurchases ?? null, locations: advanced?.locations ?? null,
            }
        })
        const roster = new Map(m.players.map(p => [p.matchPlayerId, p]))
        const evidence = statistics?.duels
        const duels = evidence == null || evidence.some(d => !roster.has(d.attackerMatchPlayerId) || !roster.has(d.victimMatchPlayerId))
            ? null : evidence.map(d => ({
                attackerUserId: roster.get(d.attackerMatchPlayerId)!.userId,
                victimUserId: roster.get(d.victimMatchPlayerId)!.userId,
                kills: Number(d.kills), openingKills: Number(d.openingKills),
            }))
        const bestRating = maxKnown(players.map(p => p.rating))
        if (bestRating != null) for (const player of players) player.mvp = Number(player.rating === bestRating)
        return {
            id: m.mapMatchId!, tournament: tournamentId, tournamentName, map: m.name,
            // Capture receipt is the persisted historical clock; reprocessing never changes it.
            date: evidenceReceivedDate && evidenceReceivedTime ? `${evidenceReceivedDate}T${evidenceReceivedTime}Z` : '',
            alpha: Number(m.alphaScore), bravo: Number(m.bravoScore),
            tournamentCompleted: tournamentCompleted ?? null, tournamentWinner: tournamentWinner ?? null, players, duels,
        }
    })
    return [...new Map(mapped.map(m => [m.id, m])).values()].sort((a, b) => a.date.localeCompare(b.date) || a.id.localeCompare(b.id))
}

export function filterMatches(matches: ReportMatch[], filters: ReportFilters, persian: boolean) {
    return matches.filter(match => {
        const valid = withinReportPeriod(match.date, filters.period, filters.from, filters.to, persian ? 'fa' : 'en')
        return valid && (filters.tournament === 'all' || match.tournament === filters.tournament) && (filters.map === 'all' || match.map === filters.map)
    }).map(match => filters.side === 'all' ? match : {
        ...match, duels: null, tournamentCompleted: null, tournamentWinner: null, players: match.players.flatMap(p => {
            const slice = p.breakdown?.sides.find(s => s.side === filters.side)
            if (slice && Number(slice.rounds) === 0) return []
            const weaponAccuracy = p.weaponAccuracy?.filter(w => w.side === filters.side) ?? null
            const roundPurchases = p.roundPurchases?.filter(r => r.side === filters.side) ?? null
            return [{
                ...p, kills: slice ? Number(slice.kills) : null, deaths: slice ? Number(slice.deaths) : null, rounds: slice ? Number(slice.rounds) : null,
                headshots: slice ? Number(slice.headshots) : null, weapons: slice?.weapons ?? null, breakdown: p.breakdown ? { ...p.breakdown, sides: slice ? [slice] : [] } : null,
                assists: null, damage: null, shots: weaponAccuracy?.reduce((sum, row) => sum + Number(row.shots), 0) ?? null,
                hits: weaponAccuracy?.reduce((sum, row) => sum + Number(row.hits), 0) ?? null, survived: null, heDamage: null, streak: null, clutchWins: null, clutchAttempts: null, openingKills: null, openingDeaths: null, plants: null, rating: null, formulaVersion: null, mvp: null,
                bombDefuses: null, friendlyFireDamage: null, tradeKills: null, flashThrows: null,
                purchaseSpending: roundPurchases?.reduce((sum, round) => sum + Number(round.spending), 0) ?? null,
                weaponAccuracy, roundPurchases, locations: p.locations?.filter(location => location.side === filters.side) ?? null,
            }]
        })
    })
}

// The persisted v1 map rating is linear in per-round inputs. Weighting by
// eligible rounds produces the same career value as summing its inputs first.
export function careerRating(entries: ReportEntry[]): number | null {
    entries = entries.filter(e => e.rating != null && e.formulaVersion === ratingFormula && e.rounds != null && e.rounds > 0)
    if (!entries.length) return null
    return entries.reduce((sum, e) => sum + e.rating! * e.rounds!, 0) / entries.reduce((sum, e) => sum + e.rounds!, 0)
}

function cupsWon(matches: ReportMatch[], id: string): number | null {
    const tournaments = new Map<string, ReportMatch[]>()
    for (const match of matches.filter(m => m.players.some(p => p.player.id === id))) {
        const group = tournaments.get(match.tournament) ?? []
        group.push(match); tournaments.set(match.tournament, group)
    }
    let cups = 0
    for (const maps of tournaments.values()) {
        const first = maps[0]
        if (first.tournamentCompleted == null || maps.some(m => m.tournamentCompleted !== first.tournamentCompleted || m.tournamentWinner !== first.tournamentWinner)) return null
        if (!first.tournamentCompleted) continue
        if (first.tournamentWinner !== 'Alpha' && first.tournamentWinner !== 'Bravo' && first.tournamentWinner !== 'Draw') return null
        if (first.tournamentWinner === 'Draw') continue
        const teams = new Set(maps.flatMap(m => m.players.filter(p => p.player.id === id).map(p => p.team)))
        if (teams.size !== 1) return null
        if (teams.has(first.tournamentWinner)) cups++
    }
    return cups
}

export function rankPlayers(matches: ReportMatch[]) {
    const byPlayer = new Map<string, ReportEntry[]>()
    for (const match of matches) for (const entry of match.players) {
        const entries = byPlayer.get(entry.player.id) ?? []
        entries.push(entry); byPlayer.set(entry.player.id, entries)
    }
    return [...byPlayer.entries()].map(([id, entries]) => {
        // Aggregate only observations that support the requested metric. Every
        // ratio uses the same map subset for numerator and denominator.
        const covered = (field: keyof ReportEntry) => entries.filter(e => typeof e[field] === 'number')
        const total = (field: keyof ReportEntry) => sumAvailable(entries.map(e => typeof e[field] === 'number' ? e[field] : null))
        const ratio = (numerator: keyof ReportEntry, denominator: keyof ReportEntry) => {
            const paired = entries.filter(e => typeof e[numerator] === 'number' && typeof e[denominator] === 'number')
            return reportRatio(sumKnown(paired.map(e => Number(e[numerator]))), sumKnown(paired.map(e => Number(e[denominator]))))
        }
        const kills = total('kills'), deaths = total('deaths'), rounds = total('rounds'), assists = total('assists')
        const wins = entries.reduce((s, e) => s + e.wins, 0)
        const rated = entries.filter(e => e.rating != null && e.formulaVersion === ratingFormula && e.rounds != null && e.rounds > 0)
        const latest = rated.at(-1), previous = rated.at(-2)
        const change = latest != null && previous != null ? latest.rating! - previous.rating! : null
        const opening = entries.filter(e => e.openingKills != null && e.openingDeaths != null)
        const openingKills = sumKnown(opening.map(e => e.openingKills)), openingDeaths = sumKnown(opening.map(e => e.openingDeaths))
        return {
            player: entries.at(-1)!.player, matches: entries.length, kills, deaths, wins, rounds, assists, rating: careerRating(entries),
            ratingMaps: rated.length, killsMaps: covered('kills').length,
            change, kd: ratio('kills', 'deaths'), winRate: wins / entries.length, name: entries.at(-1)!.player.name,
            adr: ratio('damage', 'rounds'), headshots: ratio('headshots', 'kills'), accuracy: ratio('hits', 'shots'),
            openingKills, openingDeaths, opening: reportRatio(openingKills, openingKills == null || openingDeaths == null ? null : openingKills + openingDeaths),
            survival: ratio('survived', 'rounds'), clutchRate: ratio('clutchWins', 'clutchAttempts'), clutchWins: total('clutchWins'), clutchAttempts: total('clutchAttempts'),
            utilityDamage: total('heDamage'), plants: total('plants'), streak: maxKnown(covered('streak').map(e => e.streak)),
            bombDefuses: total('bombDefuses'), friendlyFireDamage: total('friendlyFireDamage'), tradeKills: total('tradeKills'),
            flashThrows: total('flashThrows'),
            bestKills: maxKnown(covered('kills').map(e => e.kills)), mvps: total('mvp'), cups: cupsWon(matches, id),
            averageKills: reportRatio(kills, covered('kills').length), averageDeaths: reportRatio(deaths, covered('deaths').length),
            killsPerRound: ratio('kills', 'rounds'), assistsPerRound: ratio('assists', 'rounds'),
        }
    }).sort((a, b) => compareMetric(a.rating, b.rating, false) || a.player.id.localeCompare(b.player.id)).map((p, _, players) => ({ ...p, rank: p.rating == null ? null : 1 + players.filter(other => other.rating != null && other.rating > p.rating!).length }))
}
export function weaponMetrics(entries: ReportEntry[], weapon: string) {
  const kills = entries.reduce((sum, entry) => sum + Number(entry.weapons?.find(w => w.weapon === weapon)?.kills ?? 0), 0)
  const headshotKills = entries.reduce((sum, entry) => sum + Number(entry.weapons?.find(w => w.weapon === weapon)?.headshots ?? 0), 0)
  const covered = entries.filter(entry => entry.weaponAccuracy != null)
  const firearmRows = covered.flatMap(entry => entry.weaponAccuracy ?? []).filter(row => row.weapon === weapon)
  const shots = covered.length ? firearmRows.reduce((sum, row) => sum + Number(row.shots), 0) : null
  const hits = covered.length ? firearmRows.reduce((sum, row) => sum + Number(row.hits), 0) : null
  const coveredKills = covered.reduce((sum, entry) => sum + Number(entry.weapons?.find(w => w.weapon === weapon)?.kills ?? 0), 0)
  return { kills, headshotKills, shots, hits, accuracy: reportRatio(hits, shots), headshots: reportRatio(headshotKills, kills),
    killsPer100Shots: reportRatio(coveredKills * 100, shots), covered: covered.length, total: entries.length }
}
