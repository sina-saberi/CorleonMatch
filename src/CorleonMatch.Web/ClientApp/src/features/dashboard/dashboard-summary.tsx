import { Activity, Target, Trophy, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { DashboardStatCard } from './dashboard-stat-card'
import { DashboardTournamentCard } from './dashboard-tournament-card'
import { usePersonalReports } from './dashboard-report-data'
import { useGetDashboard } from '@/api/generated/dashboard/dashboard'
import { useSession } from '@/features/auth/auth-queries'

export function DashboardSummary() {
  const { t } = useTranslation()
  const query = useGetDashboard({ query: { refetchInterval: 5000 } })
  const data = query.data
  const { winRate } = usePersonalReports()
  const { user } = useSession()
  const permissions = user?.grantedPermissions ?? []

  return (
    <section aria-label={t('dashboard.summary')} className="grid grid-cols-2 gap-3 sm:grid-cols-4 2xl:grid-cols-6">
      {permissions.includes('players.view') && <DashboardStatCard icon={UsersRound} label={t('dashboard.totalPlayers')} value={data ? Number(data.totalPlayers) : null} />}
      {permissions.includes('tournaments.view') && <DashboardStatCard icon={Trophy} label={t('dashboard.activeTournaments')} value={data ? Number(data.activeTournaments) : null} />}
      {permissions.includes('reports.view') && <DashboardStatCard icon={Target} label={t('reportEvidence.personalWinRate')} value={winRate} percentage />}
      {permissions.includes('tournaments.view') && <DashboardStatCard icon={Activity} label={t('dashboard.playerReadiness')} value={data?.playerReadiness == null ? null : Number(data.playerReadiness)} percentage progress={data?.playerReadiness == null ? undefined : Number(data.playerReadiness) * 100} />}
      {permissions.includes('tournaments.view') && <DashboardTournamentCard />}
    </section>
  )
}
