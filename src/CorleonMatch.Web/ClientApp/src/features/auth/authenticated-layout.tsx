import { useTranslation } from 'react-i18next'
import { useState, type ReactNode } from 'react'
import { Outlet } from 'react-router-dom'
import { AppLayout } from '@/components/templates/app-layout'
import { useSession, useSignOut } from './auth-queries'
import { useGetPlayerProfile } from '@/api/generated/players/players'
import { useGetTournamentPlayerCatalog } from '@/api/generated/tournament-administration/tournament-administration'

export function AuthenticatedLayout({ name, pulseAction }: { name: string; pulseAction?: ReactNode }) {
  const { mutateAsync, isPending } = useSignOut()
  const { t } = useTranslation()
  const [error, setError] = useState(false)
  const { user } = useSession()
  const profile = useGetPlayerProfile(user?.id ?? '', { query: { enabled: !!user?.id, staleTime: 30_000 } })
  const canReadPlayers = user?.grantedPermissions?.some(permission =>
    ['players.view', 'users.manage', 'tournaments.create', 'tournaments.manage.all'].includes(permission)) ?? false
  useGetTournamentPlayerCatalog({ query: { enabled: canReadPlayers, staleTime: 30_000 } })

  async function signOut() {
    setError(false)
    try {
      await mutateAsync()
    } catch {
      setError(true)
    }
  }

  return (
    <AppLayout name={name} avatarUrl={profile.data?.avatarUrl??undefined} signingOut={isPending} signOutError={error ? t('header.signOutError') : ''} onSignOut={() => void signOut()} pulseAction={pulseAction}>
      <Outlet />
    </AppLayout>
  )
}
