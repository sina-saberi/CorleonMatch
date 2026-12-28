import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'

type Props = { name?: string; description?: string; open: boolean; pending: boolean; allowed: boolean; failed: boolean; onOpenChange: (open: boolean) => void; onConfirm: () => void }

export function ParticipantRemovalDialog({ name, description, open, pending, allowed, failed, onOpenChange, onConfirm }: Props) {
  const { t, i18n } = useTranslation()
  return <Dialog open={open} onOpenChange={next => { if (!pending) onOpenChange(next) }}>
    <DialogContent dir={i18n.dir()}>
      <DialogHeader><DialogTitle>{t('operations.removeParticipant', { name: name ?? '' })}</DialogTitle><DialogDescription>{description ?? t('participantWithdrawal.confirm')}</DialogDescription></DialogHeader>
      {failed && <p role="alert" className="text-sm text-destructive">{t('participantWithdrawal.error')}</p>}
      <DialogFooter>
        <Button variant="outline" disabled={pending} onClick={() => onOpenChange(false)}>{t('common.close')}</Button>
        <Button variant="destructive" disabled={!allowed || pending} onClick={onConfirm}>{t('participantWithdrawal.remove')}</Button>
      </DialogFooter>
    </DialogContent>
  </Dialog>
}
