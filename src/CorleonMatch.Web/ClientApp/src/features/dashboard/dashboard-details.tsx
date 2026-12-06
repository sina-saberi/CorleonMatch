import { DashboardHighlights } from './dashboard-highlights'
import { DashboardRecentMatches } from './dashboard-recent-matches'
import { DashboardComparison } from './dashboard-comparison'
import { DashboardActivity } from './dashboard-activity'

// Temporary visual preview data is contained in the four panels.
export function DashboardDetails() {
  return (
    <section className="grid min-w-0 grid-cols-1 gap-3 md:grid-cols-2 2xl:grid-cols-4">
      <DashboardActivity />
      <DashboardComparison />
      <DashboardRecentMatches />
      <DashboardHighlights />
    </section>
  )
}
