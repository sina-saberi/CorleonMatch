import type { ReactNode } from 'react'
import { Shuffle, CalendarDays } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Controller, useFormContext } from 'react-hook-form'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import { Button } from '@/components/ui/button'
import { FormField } from '@/components/molecules/form-field'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { LocalizedTimePicker } from '@/components/molecules/localized-time-picker'
import type { TournamentCreateValues } from './tournament-create-schema'

import { generateTournamentName } from './tournament-name-generator'
import { tournamentPreviews } from './tournament-preview-data'

export function TournamentGeneralFields({ children, immediate }: { immediate?: boolean; children?: ReactNode }) {
  const { t } = useTranslation()
  const { register, control, setValue, getValues, formState: { errors } } = useFormContext<TournamentCreateValues>()
  const error = (name: 'name' | 'description' | 'date' | 'time') => errors[name]?.message ? t(('validation.' + errors[name]?.message) as 'validation.required') : undefined
  function generate(language: 'en' | 'fa') {
    const excluded = [...tournamentPreviews.map(item => item.name), getValues('name')]
    setValue('name', generateTournamentName(language, excluded), { shouldValidate: true, shouldDirty: true })
  }
  return <Card className="border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><CalendarDays className="size-5 text-primary" />{t('createTournament.general')}</CardTitle></CardHeader>
    <CardContent className="flex flex-col gap-4">
      <FormField id="name" label={t(immediate ? 'casualMatches.name' : 'createTournament.name')} error={error('name')}>
        <div className="flex flex-col gap-2 sm:flex-row">
          <Input id="name" className="h-9 min-w-0 sm:flex-1" dir="auto" aria-invalid={!!errors.name} aria-describedby={errors.name ? 'name-error' : undefined} {...register('name')} />
          <div className="flex shrink-0 gap-2">
          <Button type="button" variant="outline" onClick={() => generate('en')} title={t('createTournament.generateEnglish')}><Shuffle />EN</Button>
          <Button type="button" variant="outline" onClick={() => generate('fa')} title={t('createTournament.generatePersian')}><Shuffle />FA</Button>
          </div>
        </div>
      </FormField>
      <FormField id="description" label={t('createTournament.description')} error={error('description')}>
        <Textarea id="description" rows={3} dir="auto" aria-invalid={!!errors.description} aria-describedby={errors.description ? 'description-error' : undefined} {...register('description')} />
      </FormField>
      {!immediate && <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Controller name="date" control={control} render={({ field, fieldState }) => <FormField id="date" label={t('createTournament.date')} error={error('date')}><LocalizedDatePicker id="date" value={field.value} onChange={field.onChange} onBlur={field.onBlur} invalid={fieldState.invalid} describedBy={fieldState.invalid ? 'date-error' : undefined} /></FormField>} />
        <Controller name="time" control={control} render={({ field, fieldState }) => <FormField id="time" label={t('createTournament.time')} error={error('time')}><LocalizedTimePicker id="time" value={field.value} onChange={field.onChange} onBlur={field.onBlur} invalid={fieldState.invalid} describedBy={fieldState.invalid ? 'time-error' : undefined} /></FormField>} />
      </div>}
      {children}
    </CardContent>
  </Card>
}
