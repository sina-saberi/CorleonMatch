import { DashboardAnalytics } from './dashboard-analytics'
import { DashboardDetails } from './dashboard-details'
import { DashboardBanner } from './dashboard-banner'
import { DashboardSummary } from './dashboard-summary'

export function DashboardPage() {
  return (
    <div className="flex flex-col gap-3">
      <DashboardBanner />
      <DashboardSummary />
      <DashboardAnalytics />
      <DashboardDetails />
    </div>
  )
}