import { useController, useFormContext } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { NumericInput } from '@/components/atoms/numeric-input'
import { FormField } from '@/components/molecules/form-field'
import type { TournamentCreateValues } from './tournament-create-schema'

type NumericKey = 'deathmatchMinutes' | 'rounds' | 'switchAfter' | 'capacity' | 'roundTime' | 'buyTime' | 'freezeTime' | 'bombTime' | 'startMoney'

export function TournamentNumberField({ name }: { name: NumericKey }) {
  const { t } = useTranslation()
  const { control } = useFormContext<TournamentCreateValues>()
  const { field, fieldState } = useController({ name, control })
  const error = fieldState.error?.message
  return <FormField id={name} label={name === 'deathmatchMinutes' ? t('casualMatches.deathmatchMinutes') : t(`createTournament.${name}` as const)} error={error ? t(('validation.' + error) as 'validation.number') : undefined}>
    <NumericInput id={name} value={field.value ?? 5} onChange={field.onChange} onBlur={field.onBlur} invalid={!!error} describedBy={error ? name + '-error' : undefined} />
  </FormField>
}
