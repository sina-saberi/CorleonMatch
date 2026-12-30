import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'

export function MonitoringDeleteDialog({ name, description, pending, error, onClose, onDelete }: {
  name: string | null
  description: string
  pending: boolean
  error?: string
  onClose: () => void
  onDelete: () => void
}) {
  const { t, i18n } = useTranslation()
  return (
    <Dialog open={name !== null} onOpenChange={open => { if (!open && !pending) onClose() }}>
      <DialogContent dir={i18n.dir()}>
        <DialogHeader>
          <DialogTitle>{t('monitoring.confirmDelete')}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>
        <p className="wrap-anywhere text-sm font-medium"><bdi>{name}</bdi></p>
        {error && <p role="alert" className="text-sm text-destructive">{error}</p>}
        <DialogFooter>
          <Button type="button" variant="outline" onClick={onClose} disabled={pending}>{t('adminSettings.cancel')}</Button>
          <Button type="button" variant="destructive" onClick={onDelete} disabled={pending}>{t('monitoring.delete')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
