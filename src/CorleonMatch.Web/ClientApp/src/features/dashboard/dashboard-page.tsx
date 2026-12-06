import { useState } from 'react'
import { useSession, useSignOut } from '@/features/auth/auth-queries'
import { DashboardWelcome } from './components/organisms/dashboard-welcome'

export function DashboardPage() {
  const { user } = useSession()
  const { mutateAsync: logout, isPending } = useSignOut()
  const [error, setError] = useState('')
  if (!user) return null

  async function signOut() {
    setError('')
    try {
      await logout()
    } catch {
      setError('Unable to sign out. Please try again.')
    }
  }

  return (
    <main className="flex flex-col items-start gap-4 p-6">
      <DashboardWelcome name={user.name} pending={isPending} error={error} onSignOut={signOut} />
    </main>
  )
}
