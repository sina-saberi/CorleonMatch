import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { useAuthStore } from '@/features/auth/auth-store'

export function DashboardPage() {
  const session = useAuthStore(state => state.session)
  const logout = useAuthStore(state => state.logout)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  if (session.status !== 'authenticated') return null

  async function signOut() {
    setPending(true)
    setError('')
    try {
      await logout()
    } catch {
      setError('Unable to sign out. Please try again.')
    } finally {
      setPending(false)
    }
  }

  return (
    <main className="flex flex-col items-start gap-4 p-6">
      <h1 className="text-2xl font-semibold">Dashboard</h1>
      <p>Welcome, {session.user.name}.</p>
      {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
      <Button onClick={signOut} disabled={pending}>{pending ? 'Signing out…' : 'Sign out'}</Button>
    </main>
  )
}
