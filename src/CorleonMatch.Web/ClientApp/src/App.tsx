import { DemoPlayerPage } from '@/features/demo-player/demo-player-page'
import { PulsePage } from '@/features/pulse/pulse-page'
import { PulseDetailsPage } from '@/features/pulse/pulse-details-page'
import { PulseNotifications } from '@/features/pulse/pulse-notifications'
import { ContentState } from '@/components/organisms/content-state'
import { canNavigate } from '@/constants/navigation'
import { useTranslation } from 'react-i18next'
import { BrowserRouter, Navigate, Route, Routes, Link, useLocation } from 'react-router-dom'
import { useTournamentRealtime } from '@/realtime/use-tournament-realtime'
import { useSession } from '@/features/auth/auth-queries'
import { LoginPage } from '@/features/auth/login-page'
import { ChangeTemporaryPasswordPage } from '@/features/auth/change-temporary-password-page'
import { DashboardPage } from '@/features/dashboard/dashboard-page'
import { ReportsPage } from '@/features/reports/reports-page'
import { SettingsPage } from '@/features/settings/settings-page'
import { SettingsRolesPage } from '@/features/settings/settings-roles-page'
import { SettingsTelegramPage } from '@/features/settings/settings-telegram-page'
import { SettingsGeneralPage } from '@/features/settings/settings-general-page'
import { SettingsArchivePage } from '@/features/settings/settings-archive-page'
import { SettingsMonitoringPage } from '@/features/settings/settings-monitoring-page'
import { SettingsLogsPage } from '@/features/settings/settings-logs-page'
import { ReportRankingsPage } from '@/features/reports/report-rankings-page'
import { ReportComparisonPage } from '@/features/reports/report-comparison-page'
import { ReportWeaponsPage } from '@/features/reports/report-weapons-page'
import { ReportMapsPage } from '@/features/reports/report-maps-page'
import { ReportEconomyPage } from '@/features/reports/report-economy-page'
import { ReportChemistryPage } from '@/features/reports/report-chemistry-page'
import { PlayerDetailsPage } from '@/features/players/player-details-page'
import { PlayerOverviewPage } from '@/features/players/player-overview-page'
import { PlayerPerformancePage } from '@/features/players/player-performance-page'
import { PlayerWeaponsPage } from '@/features/players/player-weapons-page'
import { PlayerMapsPage } from '@/features/players/player-maps-page'
import { PlayerHistoryPage } from '@/features/players/player-history-page'
import { PlayerSettingsPage } from '@/features/players/player-settings-page'
import { PlayersPage } from '@/features/players/players-page'
import { PlayerAccountPage } from '@/features/players/player-account-page'
import { CasualMatchCreatePage } from '@/features/casual-matches/casual-match-create-page'
import { MatchesPage } from '@/features/casual-matches/matches-page'
import { CasualMatchPage } from '@/features/casual-matches/casual-match-page'
import { CasualMatchEditPage } from '@/features/casual-matches/casual-match-edit-page'
import { TournamentsPage } from '@/features/tournaments/tournaments-page'
import { TournamentDetailsPage } from '@/features/tournaments/tournament-details-page'
import { TournamentOverviewPage } from '@/features/tournaments/tournament-overview-page'


import { TournamentStatisticsPage } from '@/features/tournaments/tournament-statistics-page'
import { TournamentConfigurationPage } from '@/features/tournaments/tournament-configuration-page'
import { TournamentEditPage } from '@/features/tournaments/tournament-edit-page'
import { TournamentCreatePage } from '@/features/tournaments/tournament-create-page'
import { AuthenticatedLayout } from '@/features/auth/authenticated-layout'
import { authReturnPath } from '@/features/auth/auth-return-path'
import { Button } from '@/components/ui/button'

function AppRoutes() {
  const { t } = useTranslation()
  const { user, loading, error, refresh } = useSession()
  const location = useLocation()
  const returnTo = authReturnPath(location.pathname === '/login' || location.pathname === '/change-password'
    ? new URLSearchParams(location.search).get('returnTo') : location.pathname + location.search + location.hash)
  useTournamentRealtime(user?.mustChangePassword ? undefined : user?.id, location.pathname)
  if (loading) return <main className="flex min-h-svh items-center justify-center p-4"><ContentState mode="loading" page /></main>
  if (error) return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-4 p-4">
      <ContentState mode="error" page onRetry={() => void refresh()} />
    </main>
  )
  if (user?.mustChangePassword) return <Routes>
    <Route path="/change-password" element={<ChangeTemporaryPasswordPage />} />
    <Route path="*" element={<Navigate to={`/change-password?returnTo=${encodeURIComponent(returnTo)}`} replace />} />
  </Routes>
  return (
    <Routes>
      <Route element={user ? <AuthenticatedLayout name={user.name} pulseAction={<PulseNotifications key={user.id} userId={user.id} />} /> : <Navigate to={`/login?returnTo=${encodeURIComponent(returnTo)}`} replace />}>
        <Route index element={<DashboardPage />} />
        <Route path="pulse" element={canNavigate(user, '/pulse') ? <PulsePage /> : <Navigate to="/" replace />} />
        <Route path="pulse/:id" element={canNavigate(user, '/pulse') ? <PulseDetailsPage /> : <Navigate to="/" replace />} />
        <Route path="demo-player" element={canNavigate(user, "/tournaments") ? <DemoPlayerPage /> : <Navigate to="/" replace />} />
        <Route path="players" element={canNavigate(user, "/players") ? <PlayersPage /> : <Navigate to="/" replace />} />
        <Route path="settings" element={<SettingsPage />}>
          <Route path="general" element={<SettingsGeneralPage />} />
          <Route path="monitoring" element={<SettingsMonitoringPage />} />
          <Route path="archive" element={<SettingsArchivePage />} />
          <Route path="roles" element={<SettingsRolesPage />} />
          <Route path="telegram" element={<SettingsTelegramPage />} />
          <Route path="logs" element={<SettingsLogsPage />} />
          <Route path="agent" element={<Navigate to="../general" replace />} />
        </Route>
        <Route path="reports" element={canNavigate(user, "/reports") ? <ReportsPage /> : <Navigate to="/" replace />}>
          <Route index element={<Navigate to="rankings" replace />} />
          <Route path="rankings" element={<ReportRankingsPage />} />
          <Route path="comparison" element={<ReportComparisonPage />} />
          <Route path="weapons" element={<ReportWeaponsPage />} />
          <Route path="maps" element={<ReportMapsPage />} />
          <Route path="economy" element={<ReportEconomyPage />} />
          <Route path="chemistry" element={<ReportChemistryPage />} />
        </Route>
        <Route path="players/create" element={<PlayerAccountPage />} />
        <Route path="players/:id" element={<PlayerDetailsPage />}>
          <Route index element={<Navigate to="overview" replace />} />
          <Route path="overview" element={<PlayerOverviewPage />} />
          <Route path="performance" element={<PlayerPerformancePage />} />
          <Route path="weapons" element={<PlayerWeaponsPage />} />
          <Route path="maps" element={<PlayerMapsPage />} />
          <Route path="history" element={<PlayerHistoryPage />} />
          <Route path="settings" element={<PlayerSettingsPage />} />
          <Route path="edit" element={<Navigate to="../settings" replace />} />
        </Route>
        <Route path="matches" element={canNavigate(user, "/matches") ? <MatchesPage /> : <Navigate to="/" replace />} />
        <Route path="matches/create" element={canNavigate(user, "/matches") && user?.grantedPermissions?.includes('tournaments.create') ? <CasualMatchCreatePage /> : <Navigate to="/matches" replace />} />
        <Route path="matches/:id" element={canNavigate(user, "/matches") ? <CasualMatchPage /> : <Navigate to="/" replace />} />
        <Route path="matches/:id/edit" element={canNavigate(user, "/matches") ? <CasualMatchEditPage /> : <Navigate to="/" replace />} />
        <Route path="tournaments" element={canNavigate(user, "/tournaments") ? <TournamentsPage /> : <Navigate to="/" replace />} />
        <Route path="tournaments/create" element={canNavigate(user, "/tournaments") ? <TournamentCreatePage /> : <Navigate to="/" replace />} />
        <Route path="tournaments/:id" element={canNavigate(user, "/tournaments") ? <TournamentDetailsPage /> : <Navigate to="/" replace />}>
          <Route index element={<Navigate to="overview" replace />} />
          <Route path="overview" element={<TournamentOverviewPage />} />
          <Route path="teams" element={<Navigate to="../overview" replace />} />
          <Route path="matches" element={<Navigate to="../overview" replace />} />
          <Route path="statistics" element={<TournamentStatisticsPage />} />
          <Route path="configuration" element={<TournamentConfigurationPage />} />
        </Route>
        <Route path="tournaments/:id/edit" element={canNavigate(user, "/tournaments") ? <TournamentEditPage /> : <Navigate to="/" replace />} />
        <Route path="tournaments/:id/view" element={canNavigate(user, "/tournaments") ? <TournamentEditPage readOnly /> : <Navigate to="/" replace />} />
      </Route>
      <Route path="/login" element={user ? <Navigate to={returnTo} replace /> : <LoginPage />} />
      <Route path="/change-password" element={<Navigate to={user ? returnTo : `/login?returnTo=${encodeURIComponent(returnTo)}`} replace />} />
      <Route path="*" element={
        <main className="flex min-h-svh flex-col items-center justify-center gap-4">
          <ContentState mode="error" page message={t('common.notFound')} action={<Button asChild variant="outline"><Link to="/">{t('common.returnHome')}</Link></Button>} />
        </main>
      } />
    </Routes>
  )
}

export default function App() {
  return <BrowserRouter><AppRoutes /></BrowserRouter>
}
