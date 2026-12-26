import { useState } from 'react'
import { ArrowDown, ArrowUp, GripVertical, Map, Download } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useController, useFormContext } from 'react-hook-form'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { FieldError } from '@/components/ui/field'
import { SelectableImageCard } from '@/components/molecules/selectable-image-card'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
import type { TournamentCreateValues } from './tournament-create-schema'

export function TournamentMapSelection({ single }: { single?: boolean }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const { control, getValues, setValue, trigger } = useFormContext<TournamentCreateValues>()
  const { field, fieldState } = useController({ control, name: 'maps' })
  const [dragged, setDragged] = useState<string | null>(null)
  const selected = field.value
  function changeMaps(next: string[]) {
    const warmup = getValues('warmup.maps')
    const followsTournament = warmup.length === selected.length && warmup.every((id, index) => id === selected[index])
    field.onChange(next)
    if (followsTournament || warmup.length > next.length) {
      setValue('warmup.maps', followsTournament ? [...next] : warmup.slice(0, next.length), { shouldDirty: true })
    }
    void trigger('warmup')
  }
  function move(from: number, to: number) {
    if (to < 0 || to >= selected.length || from < 0 || from === to) return
    const next = [...selected]
    const [id] = next.splice(from, 1)
    next.splice(to, 0, id)
    changeMaps(next)
  }
  return <Card className="border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><Map className="size-5 text-primary" />{t('createTournament.mapSelection')}</CardTitle><p className="text-xs text-muted-foreground">{t(single ? 'casualMatches.mapHint' : 'createTournament.mapHint')}</p></CardHeader>
    <CardContent className="flex flex-col gap-4">
      <div className="grid grid-cols-2 gap-2 md:grid-cols-3 2xl:grid-cols-4">
        {mapCatalog.filter(map => !map.warmupOnly).map(map => <SelectableImageCard key={map.id} title={map.name} image={map.image} selected={selected.includes(map.id)} onClick={() => single ? field.onChange([map.id]) : changeMaps(selected.includes(map.id) ? selected.filter(id => id !== map.id) : [...selected, map.id])}>
          {map.custom && <span title={t('createTournament.customMap')}><Download className="size-4 text-muted-foreground" /></span>}
        </SelectableImageCard>)}
      </div>
      <FieldError>{fieldState.error && t(('validation.' + fieldState.error.message) as 'validation.maps')}</FieldError>
      {!single && <div className="flex flex-col gap-2">
        <h3 className="font-medium">{t('createTournament.matchOrder')}</h3>
        {selected.map((id, index) => <div key={id} draggable onDragStart={() => setDragged(id)} onDragEnd={() => setDragged(null)} onDragOver={event => event.preventDefault()} onDrop={event => { event.preventDefault(); if (dragged) move(selected.indexOf(dragged), index); setDragged(null) }} className="flex items-center gap-2 rounded-lg border bg-background/30 p-2">
          <GripVertical className="size-4 cursor-grab text-muted-foreground" />
          <span className="w-6 text-center font-semibold text-primary">{formatNumber(index + 1, language)}</span>
          <span className="flex-1">{mapCatalog.find(map => map.id === id)?.name}</span>
          <Button type="button" variant="ghost" size="icon-sm" disabled={index === 0} aria-label={t('createTournament.moveUp')} onClick={() => move(index, index - 1)}><ArrowUp /></Button>
          <Button type="button" variant="ghost" size="icon-sm" disabled={index === selected.length - 1} aria-label={t('createTournament.moveDown')} onClick={() => move(index, index + 1)}><ArrowDown /></Button>
        </div>)}
      </div>}
    </CardContent>
  </Card>
}
