import moment from 'moment'
import { assets } from '@/constants/assets'
import type { AgentTournamentDetail, TournamentCatalogItem } from '@/api/generated/models'
import type { TournamentPreview, TournamentStatus } from './tournament-preview-data'
import type { TournamentCreateValues } from './tournament-create-schema'
import { mapCatalog } from './tournament-catalog'
const status = (value: string): TournamentStatus => {
  switch(value) { case 'Ongoing': return 'ongoing'; case 'Completed': return 'completed'; case 'Cancelled': return 'cancelled'; case 'Aborted': return 'aborted'; default: return 'upcoming' }
}
export function catalogPresentation(item: TournamentCatalogItem): TournamentPreview {
  return { id:item.id, name:item.name, status:status(item.status), archived:item.archived,
    date:`${item.scheduledDate}T${item.scheduledTime}Z`, players:Number(item.playerCount), capacity:Number(item.capacity), maps:item.maps,
    image:mapCatalog.find(m=>m.id===item.maps[0])?.image ?? assets.tournamentBackground,
    completedMatches:0, mapProgressAvailable:false, matchEvidenceAvailable:false }
}
export function detailPresentation(detail: AgentTournamentDetail): TournamentPreview {
  const presentation=catalogPresentation({id:detail.tournament.id,name:detail.tournament.name,status:detail.tournament.status,
    archived:detail.isArchived,scheduledDate:detail.tournament.scheduledDate,scheduledTime:detail.tournament.scheduledTime,
    capacity:detail.capacity,playerCount:detail.participantCount,maps:detail.maps.map(m=>m.name)})
  if(detail.run) {
    try { const results:unknown=JSON.parse(detail.run.resultsJson);if(Array.isArray(results))presentation.completedMatches=results.filter((r:unknown)=>typeof r==='object'&&r!==null&&'MapIndex' in r&&typeof r.MapIndex==='number').length } catch { /* Missing result evidence remains unknown. */ }
    presentation.mapProgressAvailable=true
  }
  return presentation
}
export function detailConfiguration(detail: AgentTournamentDetail): TournamentCreateValues {
  const local=moment.utc(`${detail.tournament.scheduledDate}T${detail.tournament.scheduledTime}`).local(),s=detail.configuration
  return {name:detail.tournament.name,description:detail.description,date:local.format('YYYY-MM-DD'),time:local.format('HH:mm'),
    capacity:Number(detail.capacity),maps:detail.maps.map(m=>m.name),rounds:Number(s.rounds),switchAfter:Number(s.switchAfter),roundTime:Number(s.roundTime),buyTime:Number(s.buyTime),freezeTime:Number(s.freezeTime),bombTime:Number(s.bombTime),startMoney:Number(s.startMoney),friendlyFire:s.friendlyFire,
    warmup:{enabled:detail.warmup.enabled,beforeEveryMap:detail.warmup.beforeEveryMap,friendlyFire:detail.warmup.friendlyFire,maps:[...new Set(detail.maps.filter(m=>m.warmupEnabled || m.warmupMapName != null).map(m=>m.warmupMapName ?? m.name))],allowedWeapons:detail.warmupWeapons},restrictedWeapons:detail.restrictedWeapons}
}
import type { CreateTournamentCommand } from '@/api/generated/models'
export function tournamentUpdateConfiguration(detail: AgentTournamentDetail, alpha: string[], bravo: string[]): CreateTournamentCommand {
  const c=detail.configuration,w=detail.warmup
  return {hostUserId:detail.hostUserId,name:detail.tournament.name,description:detail.description,
    scheduledDate:detail.tournament.scheduledDate,scheduledTime:detail.tournament.scheduledTime,
    maps:detail.maps.map(m=>m.name),capacity:detail.capacity,...c,warmupEnabled:w.enabled,beforeEveryMap:w.beforeEveryMap,
    warmupFriendlyFire:w.friendlyFire,warmupMaps:[...new Set(detail.maps.filter(m=>m.warmupEnabled || m.warmupMapName != null).map(m=>m.warmupMapName ?? m.name))],warmupWeapons:detail.warmupWeapons,restrictedWeapons:detail.restrictedWeapons,alpha,bravo}
}

export function operationPhaseKey(phase:string) {
  switch(phase) {
    case 'Starting':return 'operations.phaseStarting';case 'Prepared':return 'operations.phasePrepared';case 'Warmup':return 'operations.phaseWarmup';case 'Live':return 'operations.phaseLive';case 'Paused':return 'operations.phasePaused';case 'Resetting':return 'operations.phaseResetting';case 'MapComplete':return 'operations.phaseMapComplete';case 'Interrupted':return 'operations.phaseInterrupted';case 'Stopped':return 'operations.phaseStopped';case 'Completed':return 'operations.phaseCompleted';default:return 'operations.phaseStarting';
  }
}
