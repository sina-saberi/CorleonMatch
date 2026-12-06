import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import { AppLayout } from '@/components/templates/app-layout'
import { useSignOut } from './auth-queries'

export function AuthenticatedLayout({ name }: { name: string }) {
  const { mutateAsync, isPending } = useSignOut()
  const [error, setError] = useState('')

  async function signOut() {
    setError('')
    try {
      await mutateAsync()
    } catch {
      setError('Unable to sign out. Please try again.')
    }
  }

  return (
    <AppLayout name={name} signingOut={isPending} signOutError={error} onSignOut={() => void signOut()}>
      <Outlet />
    </AppLayout>
  )
}
