import { useState } from 'react'
import { Archive, CalendarClock, Ellipsis, Eye, Pencil, RotateCcw, Send, Square, Trash2 } from 'lucide-react'
import { Link, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { LocalizedTimePicker } from '@/components/molecules/localized-time-picker'
import { currentLocalDateTimeInput, localInputToUtcParts } from '@/lib/date-time'
import type { PulseItem } from './pulse-data'
import { usePulseOperation, type PulseAction } from './pulse-queries'
import { PulseDraftDialog } from './pulse-draft-dialog'

const actionLabels = { archive: 'archive', restore: 'restore', close: 'closePoll', delete: 'remove', publish: 'publish', retry: 'retryDelivery' } as const
export function PulseActions({ item, showDetails = true }: { item: PulseItem; showDetails?: boolean }) {
  const { t } = useTranslation()
  const { search } = useLocation()
  const [open, setOpen] = useState(false)
  const [confirm, setConfirm] = useState<PulseAction | null>(null)
  const [editing, setEditing] = useState(false)
  const [scheduled, setScheduled] = useState(false)
  const [date, setDate] = useState('')
  const [time, setTime] = useState('')
  const operation = usePulseOperation()
  const start = (action: PulseAction) => {
    if (action === 'publish') {
      const now = currentLocalDateTimeInput()
      setDate(now.date)
      setTime(now.time)
    }
    setOpen(false)
    operation.reset()
    setConfirm(action)
  }
  const parts = scheduled ? localInputToUtcParts(date, time) : undefined
  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button variant="ghost" size="icon" aria-label={t('pulse.actionsFor', { title: item.title })}><Ellipsis /></Button></PopoverTrigger>
      <PopoverContent align="end" className="w-56 p-1.5">
        {showDetails && <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setOpen(false)}><Link to={`/pulse/${item.id}${search}`}><Eye />{t('pulse.details')}</Link></Button>}
        {item.status === 'draft' && !item.sourceKey && <>
          <Button variant="ghost" className="w-full justify-start" onClick={() => { setEditing(true); setOpen(false) }}><Pencil />{t('pulse.edit')}</Button>
          <Button variant="ghost" className="w-full justify-start" onClick={() => start('publish')}><Send />{t('pulse.publish')}</Button>
        </>}
        {item.type === 'poll' && item.status === 'live' && <Button variant="ghost" className="w-full justify-start" onClick={() => start('close')}><Square />{t('pulse.closePoll')}</Button>}
        {item.status === 'archived'
          ? !item.sourceKey && !Number(item.votes) && <Button variant="ghost" className="w-full justify-start" onClick={() => start('restore')}><RotateCcw />{t('pulse.restore')}</Button>
          : <Button variant="ghost" className="w-full justify-start" onClick={() => start('archive')}><Archive />{t('pulse.archive')}</Button>}
        {(item.telegramStatus === 'failed' || item.telegramStatus === 'uncertain') && <Button variant="ghost" className="w-full justify-start" onClick={() => start('retry')}><RotateCcw />{t('pulse.retryDelivery')}</Button>}
        {item.status === 'draft' && !item.sourceKey && <Button variant="ghost" className="w-full justify-start text-destructive" onClick={() => start('delete')}><Trash2 />{t('pulse.remove')}</Button>}
      </PopoverContent>
    </Popover>
    <Dialog open={confirm !== null} onOpenChange={value => { if (!value && !operation.isPending) setConfirm(null) }}>
      <DialogContent showCloseButton={false}>
        <DialogHeader><DialogTitle>{confirm && t(`pulse.${actionLabels[confirm]}`)}</DialogTitle><DialogDescription>{t(confirm === 'retry' && item.telegramStatus === 'uncertain' ? 'pulse.uncertainDelivery' : 'pulse.actionConfirm', { title: item.title })}</DialogDescription></DialogHeader>
        {confirm === 'publish' && <>
          <div className="flex items-center justify-between gap-3"><Label htmlFor={`schedule-${item.id}`} className="flex items-center gap-2"><CalendarClock className="size-4" />{t('pulse.schedule')}</Label><Switch id={`schedule-${item.id}`} checked={scheduled} onChange={event => setScheduled(event.target.checked)} /></div>
          {scheduled && <div className="grid grid-cols-2 gap-3"><div className="grid gap-2"><Label htmlFor="pulse-publication-date">{t('pulse.publicationDate')}</Label><LocalizedDatePicker id="pulse-publication-date" value={date} onChange={setDate} /></div><div className="grid gap-2"><Label htmlFor="pulse-publication-time">{t('pulse.publicationTime')}</Label><LocalizedTimePicker id="pulse-publication-time" value={time} onChange={setTime} /></div></div>}
        </>}
        {operation.isError && <p role="alert" className="text-sm text-destructive">{t('pulse.operationFailed')}</p>}
        <DialogFooter><Button variant="outline" disabled={operation.isPending} onClick={() => setConfirm(null)}>{t('pulse.cancel')}</Button><Button variant={confirm === 'delete' ? 'destructive' : 'default'} disabled={operation.isPending || confirm === 'publish' && scheduled && !parts} onClick={async () => {
          if (!confirm) return
          try { await operation.mutateAsync({ item, action: confirm, ...parts, confirmUncertain: confirm === 'retry' && item.telegramStatus === 'uncertain' }); setConfirm(null) } catch { /* Displayed by the mutation state. */ }
        }}>{confirm && t(`pulse.${actionLabels[confirm]}`)}</Button></DialogFooter>
      </DialogContent>
    </Dialog>
    {editing && <PulseDraftDialog type={item.type} initial={item} onClose={() => setEditing(false)} />}
  </>
}
