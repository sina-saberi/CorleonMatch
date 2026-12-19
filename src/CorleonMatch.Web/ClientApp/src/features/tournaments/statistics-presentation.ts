import type { StatisticMetric, StatisticsPlayer } from '@/api/generated/models'
import { formatNumber } from '@/lib/number-format'
import type { AppLanguage } from '@/localization/i18n'

export const metricStatuses=['Complete','PendingAnalysis','NotRecorded','IncompleteEvidence','NoDeaths','NoKills','NoShots','NoWinner'] as const
export type MetricStatus=typeof metricStatuses[number]

export function statisticText(metric:StatisticMetric|undefined,language:AppLanguage,state:(key:MetricStatus)=>string,digits=0,percent=false) {
  if(metric?.status==='Complete'&&metric.value!=null)return formatNumber(Number(metric.value),language,
    percent?{style:'percent',maximumFractionDigits:1}:{minimumFractionDigits:digits,maximumFractionDigits:digits})
  const status=metricStatuses.find(s=>s===metric?.status)??'PendingAnalysis'
  if(status==='NotRecorded'||status==='NoDeaths'||status==='NoKills'||status==='NoShots'||status==='NoWinner')return '—'
  return state(status)
}

export function sortedStatisticsPlayers(players:StatisticsPlayer[],key:string,ascending:boolean) {
  return [...players].sort((a,b)=>{
    const x=a.metrics[key]?.value,y=b.metrics[key]?.value
    return x==null?y==null?a.userId.localeCompare(b.userId):1:y==null?-1:(Number(x)-Number(y))*(ascending?1:-1)
  })
}
