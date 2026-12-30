import { useState } from 'react'
import { Archive, Ellipsis, Eye, RotateCcw, Trash2 } from 'lucide-react'
import { Link, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { usePulsePreviewStore, type PulsePreview } from './pulse-preview-store'

export function PulseActions({ item }: { item: PulsePreview }) {
  const { t } = useTranslation()
  const { search } = useLocation()
  const [open, setOpen] = useState(false)
  const [confirm, setConfirm] = useState<'archive' | 'remove' | null>(null)
  const archive = usePulsePreviewStore(state => state.archive)
  const restore = usePulsePreviewStore(state => state.restore)
  const remove = usePulsePreviewStore(state => state.removeDraft)
  return <>
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild><Button variant="ghost" size="icon" aria-label={t('pulse.actionsFor', { title: item.title })}><Ellipsis /></Button></PopoverTrigger>
      <PopoverContent align="end" className="w-56 p-1.5">
        <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setOpen(false)}><Link to={`/pulse/${item.id}${search}`}><Eye />{t('pulse.details')}</Link></Button>
        {item.status === 'archived'
          ? <Button variant="ghost" className="w-full justify-start" onClick={() => { restore(item.id); setOpen(false) }}><RotateCcw />{t('pulse.restore')}</Button>
          : <Button variant="ghost" className="w-full justify-start" onClick={() => { setConfirm('archive'); setOpen(false) }}><Archive />{t('pulse.archive')}</Button>}
        {item.status === 'draft' && <Button variant="ghost" className="w-full justify-start text-destructive" onClick={() => { setConfirm('remove'); setOpen(false) }}><Trash2 />{t('pulse.remove')}</Button>}
      </PopoverContent>
    </Popover>
    <Dialog open={confirm !== null} onOpenChange={value => { if (!value) setConfirm(null) }}>
      <DialogContent showCloseButton={false}>
        <DialogHeader><DialogTitle>{t(confirm === 'remove' ? 'pulse.remove' : 'pulse.archive')}</DialogTitle><DialogDescription>{t(confirm === 'remove' ? 'pulse.removeConfirm' : 'pulse.archiveConfirm', { title: item.title })}</DialogDescription></DialogHeader>
        <DialogFooter><Button variant="outline" onClick={() => setConfirm(null)}>{t('pulse.cancel')}</Button><Button variant={confirm === 'remove' ? 'destructive' : 'default'} onClick={() => { if (confirm === 'remove') remove(item.id); else archive(item.id); setConfirm(null) }}>{t(confirm === 'remove' ? 'pulse.remove' : 'pulse.archive')}</Button></DialogFooter>
      </DialogContent>
    </Dialog>
  </>
}
