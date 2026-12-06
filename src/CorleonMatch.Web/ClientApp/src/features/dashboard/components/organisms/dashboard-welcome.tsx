import { Button } from '@/components/ui/button'
import { Alert, AlertDescription } from '@/components/ui/alert'

type DashboardWelcomeProps = {
  name: string
  pending: boolean
  error: string
  onSignOut: () => Promise<void>
}

export function DashboardWelcome({ name, pending, error, onSignOut }: DashboardWelcomeProps) {
  return (
    <>
      <h1 className="text-2xl font-semibold">Dashboard</h1>
      <p>Welcome, {name}.</p>
      {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
      <Button onClick={onSignOut} disabled={pending}>{pending ? 'Signing out…' : 'Sign out'}</Button>
    </>
  )
}
