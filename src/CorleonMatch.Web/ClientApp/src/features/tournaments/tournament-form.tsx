import { ArrowLeft, Trophy, LockKeyhole } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { FormProvider, useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useRef, useState, type ReactNode, type BaseSyntheticEvent } from 'react'
import { Button } from '@/components/ui/button'
import { PageHeader } from '@/components/organisms/page-header'
import { TournamentGeneralFields } from './tournament-general-fields'
import { TournamentMapSelection } from './tournament-map-selection'
import { TournamentSettingsFields } from './tournament-settings-fields'
import { TournamentWeaponSelection } from './tournament-weapon-selection'
import { TournamentCreateSummary } from './tournament-create-summary'
import { tournamentCreateSchema, type TournamentCreateValues } from './tournament-create-schema'

export type MatchMode = 'casual' | 'deathmatch'

type Props = { matchMode?: MatchMode; initialValues: TournamentCreateValues; mode: 'create' | 'edit' | 'readonly'; back: string; generalFields?: ReactNode; participantFields?: ReactNode; onSave?: (values: TournamentCreateValues) => void | Promise<void> }

export function TournamentForm({ matchMode, initialValues, mode, back, onSave, generalFields, participantFields }: Props) {
  const { t } = useTranslation()
  const readOnly = mode === 'readonly'
  const validate = zodResolver(tournamentCreateSchema)
  const form = useForm<TournamentCreateValues>({
    resolver: (values, context, options) => {
      const visible = matchMode === 'deathmatch'
        ? { ...initialValues, name: values.name, description: values.description, maps: values.maps,
            deathmatchMinutes: values.deathmatchMinutes, randomSpawns: values.randomSpawns, freeForAll: values.freeForAll, capacity: values.capacity, friendlyFire: values.friendlyFire, restrictedWeapons: values.restrictedWeapons }
        : matchMode === 'casual' ? { ...values, deathmatchMinutes: undefined } : values
      return validate(visible, context, options)
    },
    defaultValues: initialValues,
    mode: 'onBlur',
  })
  const [validated, setValidated] = useState(false)
  const saving = useRef(false)
  const submit = (event?: BaseSyntheticEvent) => form.handleSubmit(async values => { if (readOnly || saving.current) return; saving.current = true; try { await onSave?.(values); setValidated(false) } catch { setValidated(false) } finally { saving.current = false } }, () => setValidated(false))(event)
  return <div className="flex flex-col gap-4">
    <Button asChild variant="ghost" className="w-fit"><Link to={back}><ArrowLeft className="rtl:rotate-180" />{t(matchMode ? 'casualMatches.title' : mode === 'create' ? 'tournaments.back' : 'tournamentDetails.back')}</Link></Button>
    <PageHeader title={t(matchMode && mode === 'create' ? 'casualMatches.create' : mode === 'create' ? 'tournaments.create' : readOnly ? 'tournamentDetails.viewConfiguration' : 'tournamentDetails.editConfiguration')} description={t(matchMode ? mode === 'create' ? 'casualMatches.setup' : 'casualMatches.configurationHelp' : 'createTournament.subtitle')} icon={Trophy} />
    {readOnly && <div className="flex items-center gap-2 rounded-lg border bg-card p-3 text-sm text-muted-foreground"><LockKeyhole className="size-4 shrink-0 text-primary" />{t('tournamentDetails.locked')}</div>}
    <FormProvider {...form}>
      <form noValidate onSubmit={submit} onChange={() => setValidated(false)} className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_19rem] 2xl:grid-cols-[minmax(0,1fr)_22rem]">
        <fieldset disabled={readOnly || form.formState.isSubmitting} className="flex min-w-0 flex-col gap-3">
          <TournamentGeneralFields immediate={!!matchMode}>{generalFields}</TournamentGeneralFields>
          <TournamentMapSelection single={!!matchMode} />
          <TournamentSettingsFields matchMode={matchMode} />
          <TournamentWeaponSelection standalone={!!matchMode} />
          {participantFields}
        </fieldset>
        <div className="min-w-0 max-lg:contents xl:sticky xl:top-0">
          <TournamentCreateSummary matchMode={matchMode} validated={validated} onCreate={() => void submit()} mode={mode} back={back} />
        </div>
      </form>
    </FormProvider>
  </div>
}
