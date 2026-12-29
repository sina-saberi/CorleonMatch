import { useState } from 'react'
import { Timer, Settings2, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useController, useFormContext, useWatch } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter, DialogTrigger } from '@/components/ui/dialog'
import { FieldError } from '@/components/ui/field'
import { ConfigurationMapList } from '@/components/organisms/match-configuration-view'
import { resolveLanguage } from '@/localization/i18n'
import { TournamentWarmupWeaponPicker } from './tournament-warmup-weapon-picker'
import type { TournamentCreateValues } from './tournament-create-schema'

type Warmup = TournamentCreateValues['warmup']

export function TournamentWarmupFields({ readOnly = false }: { readOnly?: boolean }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { control, trigger, formState: { errors } } = useFormContext<TournamentCreateValues>()
  const { field } = useController({ control, name: 'warmup' })
  const maps = useWatch({ control, name: 'maps' })
  const [open, setOpen] = useState(false)
  const [draft, setDraft] = useState<Warmup>(field.value)
  const invalidWeapons = draft.allowedWeapons.length === 0

  function changeOpen(next: boolean) {
    if (next) setDraft(field.value)
    setOpen(next)
  }

  return <div className="flex flex-col gap-1">
    <Dialog open={open} onOpenChange={changeOpen}>
      <DialogTrigger asChild>
        <Button type="button" variant="outline" className="h-auto min-h-10 w-full justify-start gap-2" ref={field.ref} aria-invalid={!!errors.warmup}>
          <Timer className="size-4 shrink-0 text-primary" />
          <span className="flex-1 text-start">{t('warmup.title')}</span>
          <span className="text-xs text-muted-foreground">{t(field.value.enabled ? 'warmup.on' : 'warmup.off')}</span>
          <Settings2 className="size-4 shrink-0" />
        </Button>
      </DialogTrigger>
      <DialogContent dir={language === 'fa' ? 'rtl' : 'ltr'} className="dark grid max-h-[85dvh] grid-rows-[auto_minmax(0,1fr)_auto] gap-3 overflow-hidden sm:max-w-3xl" showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>{t('warmup.title')}</DialogTitle>
          <DialogDescription>{t('warmup.deathmatch')}</DialogDescription>
        </DialogHeader>
        <div className="min-h-0 min-w-0 overflow-y-auto [scrollbar-width:thin] overscroll-contain p-1">
          <fieldset disabled={readOnly} className="flex min-w-0 flex-col gap-4">
          <div className="grid grid-cols-2 gap-2">
            <Button type="button" variant={draft.enabled ? 'default' : 'outline'} aria-pressed={draft.enabled} onClick={() => setDraft(old => ({ ...old, enabled: true }))}>{t('warmup.on')}</Button>
            <Button type="button" variant={!draft.enabled ? 'default' : 'outline'} aria-pressed={!draft.enabled} onClick={() => setDraft(old => ({ ...old, enabled: false }))}>{t('warmup.off')}</Button>
          </div>
          {draft.enabled && <>
            <label className="flex items-center gap-2 rounded-lg border p-3 text-sm">
              <input type="checkbox" className="size-4 accent-primary" checked={draft.friendlyFire}
                onChange={event => setDraft(old => ({ ...old, friendlyFire: event.target.checked }))} />
              {t('warmup.friendlyFire')}
            </label>
            {maps.length > 0 && <section className="flex flex-col gap-2 border-t pt-3">
              <h3 className="font-semibold">{t('warmup.maps')}</h3>
              <ConfigurationMapList ids={maps} />
            </section>}
            <div className="border-t pt-3"><TournamentWarmupWeaponPicker value={draft.allowedWeapons} onChange={allowedWeapons => setDraft(old => ({ ...old, allowedWeapons }))} />{invalidWeapons && <FieldError>{t('validation.warmupWeapons')}</FieldError>}</div>
          </>}
          <div className="flex gap-2 rounded-lg border p-3 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" />{t('warmup.manualStart')}</div>
          </fieldset>
        </div>
        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => setOpen(false)}>{t('createTournament.cancel')}</Button>
          <Button type="button" disabled={readOnly || (draft.enabled && invalidWeapons)} onClick={() => { field.onChange(draft); field.onBlur(); void trigger('warmup'); setOpen(false) }}>{t('warmup.applyConfig')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
    {errors.warmup?.allowedWeapons && <FieldError>{t('validation.warmupWeapons')}</FieldError>}
  </div>
}
