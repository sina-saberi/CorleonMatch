import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { useSession, useSignOut } from '@/features/auth/auth-queries'

export function DashboardPage() {
  const { user } = useSession()
  const { mutateAsync: logout } = useSignOut()
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  if (!user) return null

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
      <p>Welcome, {user.name}.</p>
      {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
      <Button onClick={signOut} disabled={pending}>{pending ? 'Signing out…' : 'Sign out'}</Button>
    </main>
  )
}
