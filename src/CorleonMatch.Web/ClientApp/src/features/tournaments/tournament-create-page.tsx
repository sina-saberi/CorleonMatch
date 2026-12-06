import { Navigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useState } from 'react'
import { useSession } from '@/features/auth/auth-queries'
import { resolveLanguage } from '@/localization/i18n'
import { TournamentForm } from './tournament-form'
import { tournamentDefaults } from './tournament-create-schema'

export function TournamentCreatePage() {
  const { i18n } = useTranslation()
  const { user } = useSession()
  const [defaults] = useState(() => tournamentDefaults(resolveLanguage(i18n.resolvedLanguage)))
  if (!user?.roles.includes('Administrator')) return <Navigate to="/tournaments" replace />
  return <TournamentForm initialValues={defaults} mode="create" back="/tournaments" />
}
