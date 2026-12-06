import { Settings, Swords, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Controller, useFormContext } from 'react-hook-form'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { TournamentNumberField } from './tournament-number-field'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentSettingsFields() {
  const { t } = useTranslation()
  const { control } = useFormContext<TournamentCreateValues>()
  return <>
    <Card className="border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Swords className="size-5 text-primary" />{t('createTournament.matchSettings')}</CardTitle></CardHeader>
      <CardContent className="flex flex-col gap-3">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3"><TournamentNumberField name="rounds" /><TournamentNumberField name="switchAfter" /><TournamentNumberField name="capacity" /></div>
        <div className="flex items-start gap-2 rounded-lg border bg-background/30 p-3 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" /><span>{t('createTournament.balanceRequired')}</span></div>
      </CardContent>
    </Card>
    <Card className="border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Settings className="size-5 text-primary" />{t('createTournament.serverSettings')}</CardTitle></CardHeader>
      <CardContent className="flex flex-col gap-3">
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-3"><TournamentNumberField name="roundTime" /><TournamentNumberField name="buyTime" /><TournamentNumberField name="freezeTime" /><TournamentNumberField name="bombTime" /><TournamentNumberField name="startMoney" /></div>
        <Controller name="friendlyFire" control={control} render={({ field }) => <label className="flex items-center gap-3 rounded-lg border bg-background/30 p-3 text-sm"><input type="checkbox" checked={field.value} onChange={event => field.onChange(event.target.checked)} onBlur={field.onBlur} className="size-4 accent-primary" />{t('createTournament.friendlyFire')}</label>} />
      </CardContent>
    </Card>
  </>
}
