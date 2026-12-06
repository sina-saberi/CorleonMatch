import { Activity, Target, Trophy, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { DashboardStatCard } from './dashboard-stat-card'
import { DashboardTournamentCard } from './dashboard-tournament-card'

export function DashboardSummary() {
  const { t } = useTranslation()

  // Temporary UI preview data. Replace with real dashboard query results.
  return (
    <section aria-label={t('dashboard.summary')} className="grid grid-cols-2 gap-3 sm:grid-cols-4 2xl:grid-cols-6">
      <DashboardStatCard icon={UsersRound} label={t('dashboard.totalPlayers')} value={24} progress={80} growth={0.14} />
      <DashboardStatCard icon={Trophy} label={t('dashboard.activeTournaments')} value={3} progress={60} growth={0.05} />
      <DashboardStatCard icon={Target} label={t('dashboard.winRate')} value={0.64} percentage progress={64} growth={0.07} />
      <DashboardStatCard icon={Activity} label={t('dashboard.playerReadiness')} value={0.92} percentage progress={92} growth={0.03} />
      <DashboardTournamentCard />
    </section>
  )
}