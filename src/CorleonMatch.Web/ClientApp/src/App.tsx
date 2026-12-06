import { useTranslation } from 'react-i18next'
import { BrowserRouter, Navigate, Route, Routes, Link } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { LoginPage } from '@/features/auth/login-page'
import { DashboardPage } from '@/features/dashboard/dashboard-page'
import { TournamentsPage } from '@/features/tournaments/tournaments-page'
import { TournamentDetailsPage } from '@/features/tournaments/tournament-details-page'
import { TournamentCreatePage } from '@/features/tournaments/tournament-create-page'
import { AuthenticatedLayout } from '@/features/auth/authenticated-layout'
import { Button } from '@/components/ui/button'

function AppRoutes() {
  const { t } = useTranslation()
  const { user, loading, error, refresh } = useSession()
  if (loading) return <main className="flex min-h-svh items-center justify-center" role="status">{t('common.loading')}</main>
  if (error) return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-4 p-4">
      <p>{t('common.connectionError')}</p>
      <Button onClick={() => void refresh()}>{t('common.retry')}</Button>
    </main>
  )
  return (
    <Routes>
      <Route element={user ? <AuthenticatedLayout name={user.name} /> : <Navigate to="/login" replace />}>
        <Route index element={<DashboardPage />} />
        <Route path="tournaments" element={<TournamentsPage />} />
        <Route path="tournaments/create" element={<TournamentCreatePage />} />
        <Route path="tournaments/:id" element={<TournamentDetailsPage />} />
      </Route>
      <Route path="/login" element={user ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route path="*" element={
        <main className="flex min-h-svh flex-col items-center justify-center gap-4">
          <h1 className="text-xl font-semibold">{t('common.notFound')}</h1>
          <Link className="underline" to="/">{t('common.returnHome')}</Link>
        </main>
      } />
    </Routes>
  )
}

export default function App() {
  return <BrowserRouter><AppRoutes /></BrowserRouter>
}
