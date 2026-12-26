import { useEffect, useState } from 'react'
import { createPortal } from 'react-dom'
import { BottomSheet } from '@/components/molecules/bottom-sheet'
import { useMobilePageActions } from '@/components/templates/mobile-page-actions-context'
import { CalendarDays, Clock, Map, ShieldBan, Swords, Target, Trophy, UsersRound } from 'lucide-react'
import { useFormContext, useWatch } from 'react-hook-form'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { resolveLanguage } from '@/localization/i18n'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { mapCatalog } from '@/constants/game-catalog'
import type { MatchMode } from './tournament-form'
import { TournamentWarmupFields } from './tournament-warmup-fields'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentCreateSummary({ onCreate, validated, mode, back, matchMode }: { matchMode?: MatchMode; onCreate: () => void; validated: boolean; mode: 'create' | 'edit' | 'readonly'; back: string }) {
  const { t, i18n } = useTranslation()
  const { control, formState: { isSubmitting } } = useFormContext<TournamentCreateValues>()
  const values = useWatch({ control })
  const [mobile, setMobile] = useState(() => !window.matchMedia('(min-width: 64rem)').matches)
  const [open, setOpen] = useState(false)
  const actionHost = useMobilePageActions()
  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 64rem)')
    const update = () => { setMobile(!desktop.matches); if (desktop.matches) setOpen(false) }
    desktop.addEventListener('change', update)
    return () => desktop.removeEventListener('change', update)
  }, [])
  const language = resolveLanguage(i18n.resolvedLanguage)
  const number = (value?: number) => value !== undefined && Number.isFinite(value) ? formatNumber(value, language) : '—'
  const rows = [
    ...(matchMode ? [
      { icon: Swords, label: t('casualMatches.mode'), value: t(matchMode === 'casual' ? 'casualMatches.casual' : 'casualMatches.deathmatch') },
    ] : [
      { icon: CalendarDays, label: t('createTournament.date'), value: values.date ? formatDateTime(values.date, language, 'shortDate') : '—' },
      { icon: Clock, label: t('createTournament.time'), value: values.time?.replace(/[0-9]/g, digit => number(Number(digit))) || '—' },
    ]),
    { icon: UsersRound, label: t('createTournament.capacity'), value: number(values.capacity) },
    { icon: Map, label: t('createTournament.mapSelection'), value: matchMode ? mapCatalog.find(map => map.id === values.maps?.[0])?.name : number(values.maps?.length) },
    ...(matchMode === 'deathmatch' ? [{
      icon: Clock, label: t('casualMatches.deathmatchMinutes'), value: number(values.deathmatchMinutes),
    }] : [{ icon: Swords, label: t('createTournament.rounds'), value: number(values.rounds) }]),
    ...(matchMode ? [] : [{ icon: Target, label: t('createTournament.totalRounds'), value: number((values.maps?.length ?? 0) * (values.rounds ?? 0)) }]),
    { icon: ShieldBan, label: t('createTournament.weaponRestrictions'), value: number(values.restrictedWeapons?.length) },
  ]
  const content = <div className="flex flex-col gap-3">
      {rows.map(({ icon: Icon, label, value }) => <div key={label} className="flex items-center gap-2 text-sm"><Icon className="size-4 shrink-0 text-primary" /><span className="flex-1 text-muted-foreground">{label}</span><span className="font-medium tabular-nums">{value}</span></div>)}
      {!matchMode && <TournamentWarmupFields readOnly={mode === 'readonly'} />}
      <div className="flex flex-col gap-2 border-t pt-3">{mode !== 'readonly' && <Button type="button" disabled={isSubmitting} onClick={() => { if (matchMode) setOpen(false); onCreate() }} size="lg"><Trophy />{t(matchMode ? 'casualMatches.create' : mode === 'edit' ? 'tournamentDetails.saveChanges' : 'tournaments.create')}</Button>}<Button asChild variant="outline"><Link to={back}>{t(mode === 'readonly' ? 'tournamentDetails.back' : 'createTournament.cancel')}</Link></Button></div>
      {validated && <p role="status" className="rounded-lg border border-primary/30 bg-primary/10 p-3 text-sm">{t(mode === 'edit' ? 'tournamentDetails.previewSaved' : 'createTournament.validated')}</p>}
  </div>
  if (mobile) return actionHost ? createPortal(
    <div className="mx-auto w-full max-w-md px-3 py-2">
      <BottomSheet title={t(matchMode ? 'casualMatches.summary' : 'createTournament.summary')} open={open} onOpenChange={setOpen} trigger={<Button type="button" className="w-full" size="lg"><Trophy />{t(matchMode ? 'casualMatches.summary' : 'createTournament.summary')}</Button>}>
        {content}
      </BottomSheet>
    </div>, actionHost) : null
  return <Card className="w-full border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><Trophy className="size-5 text-primary" />{t(matchMode ? 'casualMatches.summary' : 'createTournament.summary')}</CardTitle></CardHeader>
    <CardContent>{content}</CardContent>
  </Card>
}
