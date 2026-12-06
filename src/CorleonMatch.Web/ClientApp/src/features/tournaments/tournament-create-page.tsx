import { ArrowLeft, Trophy } from 'lucide-react'
import { Link, Navigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { FormProvider, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'
import { PageHeader } from '@/components/organisms/page-header'
import { TournamentGeneralFields } from './tournament-general-fields'
import { TournamentMapSelection } from './tournament-map-selection'
import { TournamentSettingsFields } from './tournament-settings-fields'
import { TournamentWeaponSelection } from './tournament-weapon-selection'
import { TournamentCreateSummary } from './tournament-create-summary'
import { tournamentCreateSchema, tournamentDefaults, type TournamentCreateValues } from './tournament-create-schema'

export function TournamentCreatePage() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const [defaults] = useState(() => tournamentDefaults(resolveLanguage(i18n.resolvedLanguage)))
  const form = useForm<TournamentCreateValues>({ resolver: zodResolver(tournamentCreateSchema), defaultValues: defaults, mode: 'onBlur' })
  const [validated, setValidated] = useState(false)
  if (!user?.roles.includes('Administrator')) return <Navigate to="/tournaments" replace />
  return <div className="flex flex-col gap-4">
    <Button asChild variant="ghost" className="w-fit"><Link to="/tournaments"><ArrowLeft className="rtl:rotate-180" />{t('tournaments.back')}</Link></Button>
    <PageHeader title={t('tournaments.create')} description={t('createTournament.subtitle')} icon={Trophy} />
    <FormProvider {...form}>
      <form noValidate onSubmit={form.handleSubmit(() => setValidated(true), () => setValidated(false))} onChange={() => setValidated(false)} className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_19rem] 2xl:grid-cols-[minmax(0,1fr)_22rem]">
        <div className="flex min-w-0 flex-col gap-3">
          <TournamentGeneralFields />
          <TournamentMapSelection />
          <TournamentSettingsFields />
          <TournamentWeaponSelection />
        </div>
        <div className="flex min-w-0 flex-col gap-3 xl:sticky xl:top-0">
          <TournamentCreateSummary />
          {validated && <p role="status" className="rounded-lg border border-primary/30 bg-primary/10 p-3 text-sm">{t('createTournament.validated')}</p>}
        </div>
      </form>
    </FormProvider>
  </div>
}
