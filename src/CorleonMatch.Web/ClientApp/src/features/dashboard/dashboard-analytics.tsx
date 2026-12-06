import { DashboardWeapons } from './dashboard-weapons'
import { DashboardPerformance } from './dashboard-performance'
import { DashboardLeaderboard } from './dashboard-leaderboard'

export function DashboardAnalytics() {
  return (
    <section className="grid min-w-0 grid-cols-1 gap-3 md:grid-cols-2 xl:grid-cols-4 2xl:grid-cols-3">
      <DashboardWeapons />
      <DashboardPerformance />
      <DashboardLeaderboard />
    </section>
  )
}