import { Settings, Swords, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Controller, useFormContext } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { TournamentNumberField } from './tournament-number-field'
import type { TournamentCreateValues } from './tournament-create-schema'

import type { MatchMode } from './tournament-form'

export function TournamentSettingsFields({ matchMode }: { matchMode?: MatchMode }) {
  const { t, i18n } = useTranslation()
  const { control, setValue, watch } = useFormContext<TournamentCreateValues>()
  const deathmatch = matchMode === 'deathmatch'
  const freeForAll = watch('freeForAll') ?? true
  return <>
    <Card className="border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Swords className="size-5 text-primary" />{t('createTournament.matchSettings')}</CardTitle></CardHeader>
      <CardContent className="flex flex-col gap-3">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          {deathmatch ? <div className="space-y-2 sm:col-span-2">
            <TournamentNumberField name="deathmatchMinutes" />
            <div className="flex flex-wrap gap-2">
              {[5, 10].map(minutes => <Button key={minutes} type="button" size="sm" variant="outline"
                onClick={() => setValue('deathmatchMinutes', minutes, { shouldValidate: true, shouldDirty: true })}>
                {t('casualMatches.duration', { duration: formatNumber(minutes, resolveLanguage(i18n.resolvedLanguage)) })}
              </Button>)}
            </div>
            <p className="text-xs text-muted-foreground">{t('casualMatches.durationHint')}</p>
          </div> : <><TournamentNumberField name="rounds" /><TournamentNumberField name="switchAfter" /></>}
          <TournamentNumberField name="capacity" />
        </div>
        <div className="flex items-start gap-2 rounded-lg border bg-background/30 p-3 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" /><span>{t(matchMode ? 'casualMatches.setupRoster' : 'createTournament.balanceRequired')}</span></div>
      </CardContent>
    </Card>
    <Card className="border ring-0">
      <CardHeader><CardTitle className="flex items-center gap-2"><Settings className="size-5 text-primary" />{t('createTournament.serverSettings')}</CardTitle></CardHeader>
      <CardContent className="flex flex-col gap-3">
        {!deathmatch && <div className="grid grid-cols-2 gap-3 lg:grid-cols-3"><TournamentNumberField name="roundTime" /><TournamentNumberField name="buyTime" /><TournamentNumberField name="freezeTime" /><TournamentNumberField name="bombTime" /><TournamentNumberField name="startMoney" /></div>}
        {deathmatch && <>
          {(['randomSpawns', 'freeForAll'] as const).map(name => <Controller key={name} name={name} control={control} render={({ field }) => <label className="flex items-center gap-3 rounded-lg border bg-background/30 p-3 text-sm"><input type="checkbox" checked={field.value ?? true} onChange={event => field.onChange(event.target.checked)} onBlur={field.onBlur} className="size-4 accent-primary" />{t(`casualMatches.${name}`)}</label>} />)}
        </>}
        {(!deathmatch || !freeForAll) && <Controller name="friendlyFire" control={control} render={({ field }) => <label className="flex items-center gap-3 rounded-lg border bg-background/30 p-3 text-sm"><input type="checkbox" checked={field.value} onChange={event => field.onChange(event.target.checked)} onBlur={field.onBlur} className="size-4 accent-primary" />{t('createTournament.friendlyFire')}</label>} />}
      </CardContent>
    </Card>
  </>
}
