import { useTranslation } from 'react-i18next'
import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import { AppLayout } from '@/components/templates/app-layout'
import { useSignOut } from './auth-queries'

export function AuthenticatedLayout({ name }: { name: string }) {
  const { mutateAsync, isPending } = useSignOut()
  const { t } = useTranslation()
  const [error, setError] = useState(false)

  async function signOut() {
    setError(false)
    try {
      await mutateAsync()
    } catch {
      setError(true)
    }
  }

  return (
    <AppLayout name={name} signingOut={isPending} signOutError={error ? t('header.signOutError') : ''} onSignOut={() => void signOut()}>
      <Outlet />
    </AppLayout>
  )
}
