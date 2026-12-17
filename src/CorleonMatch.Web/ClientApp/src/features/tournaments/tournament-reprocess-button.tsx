import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { RefreshCw } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { reprocessTournament, getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'

export function TournamentReprocessButton({ id, disabled }: { id: string; disabled: boolean }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [requestId, setRequestId] = useState<string | null>(null)
  const mutation = useMutation({
    mutationFn: (requestId: string) => reprocessTournament(id, { tournamentId: id, requestId }),
    onSuccess: async () => {
      await cache.invalidateQueries({ queryKey: getGetTournamentResultsQueryKey(id) })
      setRequestId(null)
    },
  })
  return <>
    <Button type="button" variant="outline" size="sm" disabled={disabled || mutation.isPending} onClick={() => { mutation.reset(); setRequestId(crypto.randomUUID()) }}><RefreshCw />{t('reprocessTournament.title')}</Button>
    <Dialog open={requestId !== null} onOpenChange={open => { if (!open && !mutation.isPending) setRequestId(null) }}>
      <DialogContent className="dark" showCloseButton={false}>
        <DialogHeader><DialogTitle>{t('reprocessTournament.title')}</DialogTitle><DialogDescription>{t('reprocessTournament.confirm')}</DialogDescription></DialogHeader>
        {mutation.isError && <p role="alert" className="text-sm text-destructive">{t('reprocessTournament.error')}</p>}
        <DialogFooter><Button variant="outline" disabled={mutation.isPending} onClick={() => setRequestId(null)}>{t('common.close')}</Button><Button disabled={mutation.isPending || disabled} onClick={() => { if (requestId) mutation.mutate(requestId) }}>{t('reprocessTournament.title')}</Button></DialogFooter>
      </DialogContent>
    </Dialog>
    {mutation.isSuccess && <span role="status" className="text-xs text-muted-foreground">{t('reprocessTournament.queued')}</span>}
  </>
}
