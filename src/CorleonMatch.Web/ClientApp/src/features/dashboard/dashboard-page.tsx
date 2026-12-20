import { useSession } from '@/features/auth/auth-queries'
import { DashboardAnalytics } from './dashboard-analytics'
import { DashboardDetails } from './dashboard-details'
import { DashboardBanner } from './dashboard-banner'
import { DashboardSummary } from './dashboard-summary'

export function DashboardPage() {
  const { user } = useSession()
  const permissions = user?.grantedPermissions ?? []
  return (
    <div className="flex flex-col gap-3">
      <DashboardBanner />
      <DashboardSummary />
      {permissions.includes('reports.view') && <DashboardAnalytics />}
      {permissions.includes('tournaments.view') && <DashboardDetails />}
    </div>
  )
}