import { BrowserRouter, Navigate, Route, Routes, Link } from 'react-router-dom'
import { useSession } from '@/features/auth/auth-queries'
import { LoginPage } from '@/features/auth/login-page'
import { DashboardPage } from '@/features/dashboard/dashboard-page'
import { AuthenticatedLayout } from '@/features/auth/authenticated-layout'
import { Button } from '@/components/ui/button'

function AppRoutes() {
  const { user, loading, error, refresh } = useSession()
  if (loading) return <main className="flex min-h-svh items-center justify-center" role="status">Loading…</main>
  if (error) return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-4 p-4">
      <p>Unable to connect to the server.</p>
      <Button onClick={() => void refresh()}>Retry</Button>
    </main>
  )
  return (
    <Routes>
      <Route element={user ? <AuthenticatedLayout name={user.name} /> : <Navigate to="/login" replace />}>
        <Route index element={<DashboardPage />} />
      </Route>
      <Route path="/login" element={user ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route path="*" element={
        <main className="flex min-h-svh flex-col items-center justify-center gap-4">
          <h1 className="text-xl font-semibold">Page not found</h1>
          <Link className="underline" to="/">Return home</Link>
        </main>
      } />
    </Routes>
  )
}

export default function App() {
  return <BrowserRouter><AppRoutes /></BrowserRouter>
}
