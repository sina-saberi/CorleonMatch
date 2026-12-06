import { BrowserRouter, Navigate, Route, Routes, Link } from 'react-router-dom'
import { useAuthStore } from '@/features/auth/auth-store'
import { LoginPage } from '@/features/auth/login-page'
import { DashboardPage } from '@/features/dashboard/dashboard-page'
import { Button } from '@/components/ui/button'

function AppRoutes() {
    const session = useAuthStore(state => state.session)
    const refresh = useAuthStore(state => state.refresh)
    if (session.status === 'loading') return <main className="flex min-h-svh items-center justify-center" role="status">Loading…</main>;
    if (session.status === 'error') {
        return (
            <main className="flex min-h-svh flex-col items-center justify-center gap-4 p-4">
                <p>Unable to connect to the server.</p>
                <Button onClick={() => void refresh()}>Retry</Button>
            </main>
        )
    }

    return (
        <Routes>
            <Route path="/" element={session.status === 'authenticated' ? <DashboardPage /> : <Navigate to="/login" replace />} />
            <Route path="/login" element={session.status === 'authenticated' ? <Navigate to="/" replace /> : <LoginPage />} />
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
    return (
        <BrowserRouter>
            
                <AppRoutes />
            
        </BrowserRouter>
    )
}
