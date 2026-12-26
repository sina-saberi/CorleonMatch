import { useState } from 'react'
import { Timer, Settings2, ShieldCheck, Download } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useController, useFormContext, useWatch } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter, DialogTrigger } from '@/components/ui/dialog'
import { FieldError } from '@/components/ui/field'
import { SelectableImageCard } from '@/components/molecules/selectable-image-card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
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
  const max = maps.length
  const invalidMaps = draft.maps.length === 0 || draft.maps.length > max
  const invalidWeapons = draft.allowedWeapons.length === 0
  const number = (n: number) => formatNumber(n, language)

  function changeOpen(next: boolean) {
    if (next) setDraft({ ...field.value, maps: [...field.value.maps], allowedWeapons: [...field.value.allowedWeapons] })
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
            <div className="grid gap-2 sm:grid-cols-2">
              {(['beforeEveryMap', 'friendlyFire'] as const).map(key => <label key={key} className="flex items-center gap-2 rounded-lg border p-3 text-sm"><input type="checkbox" className="size-4 accent-primary" checked={draft[key]} onChange={event => setDraft(old => ({ ...old, [key]: event.target.checked }))} />{t(`warmup.${key}` as const)}</label>)}
            </div>
            <section className="flex flex-col gap-2 border-t pt-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h3 className="font-semibold">{t('warmup.maps')}</h3>
                <Button type="button" size="sm" variant="outline" onClick={() => setDraft(old => ({ ...old, maps: [...maps] }))}>{t('warmup.sameMaps')}</Button>
              </div>
              <p className="text-xs text-muted-foreground">{t('warmup.mapLimit', { selected: number(draft.maps.length), max: number(max) })}</p>
              <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
                {mapCatalog.map(map => {
                  const selected = draft.maps.includes(map.id)
                  const blocked = !selected && draft.maps.length >= max
                  return <div key={map.id} className={blocked ? 'opacity-45' : undefined}><SelectableImageCard title={map.name} image={map.image} selected={selected} disabled={blocked} onClick={() => setDraft(old => ({ ...old, maps: selected ? old.maps.filter(id => id !== map.id) : [...old.maps, map.id] }))}>{map.custom && <Download className="size-4 text-muted-foreground" />}{selected && <span className="text-xs text-primary">{number(draft.maps.indexOf(map.id) + 1)}</span>}</SelectableImageCard></div>
                })}
              </div>
              {invalidMaps && <FieldError>{t('validation.warmupMaps')}</FieldError>}
            </section>
            <div className="border-t pt-3"><TournamentWarmupWeaponPicker value={draft.allowedWeapons} onChange={allowedWeapons => setDraft(old => ({ ...old, allowedWeapons }))} />{invalidWeapons && <FieldError>{t('validation.warmupWeapons')}</FieldError>}</div>
          </>}
          <div className="flex gap-2 rounded-lg border p-3 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0 text-primary" />{t('warmup.manualStart')}</div>
          </fieldset>
        </div>
        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => setOpen(false)}>{t('createTournament.cancel')}</Button>
          <Button type="button" disabled={readOnly || (draft.enabled && (invalidMaps || invalidWeapons))} onClick={() => { field.onChange(draft); field.onBlur(); void trigger('warmup'); setOpen(false) }}>{t('warmup.applyConfig')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
    {errors.warmup?.maps && <FieldError>{t('validation.warmupMaps')}</FieldError>}
    {errors.warmup?.allowedWeapons && <FieldError>{t('validation.warmupWeapons')}</FieldError>}
  </div>
}
