import { useRef, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { RefreshCw } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { reprocessTournament, getGetTournamentResultsQueryKey } from '@/api/generated/tournament-results/tournament-results'

export function MatchReprocessButton({ id, disabled, processing, standalone = false }: { id: string; disabled: boolean; processing: boolean; standalone?: boolean }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [requestId, setRequestId] = useState<string | null>(null)
  const submitting = useRef(false)
  const mutation = useMutation({
    mutationFn: (requestId: string) => reprocessTournament(id, { tournamentId: id, requestId }),
    retry: false,
    onSettled: () => { submitting.current = false },
    onSuccess: async () => {
      await cache.invalidateQueries({ queryKey: getGetTournamentResultsQueryKey(id) })
      setRequestId(null)
    },
  })
  const busy = processing || mutation.isPending
  const title = t(standalone ? 'reprocessMatch.title' : 'reprocessTournament.title')
  return <>
    <Button type="button" variant="outline" size="sm" disabled={disabled || busy} aria-busy={busy} onClick={() => { mutation.reset(); setRequestId(crypto.randomUUID()) }}><RefreshCw aria-hidden="true" className={busy ? 'animate-spin' : undefined} />{title}</Button>
    <Dialog open={requestId !== null} onOpenChange={open => { if (!open && !mutation.isPending) setRequestId(null) }}>
      <DialogContent className="dark" showCloseButton={false}>
        <DialogHeader><DialogTitle>{title}</DialogTitle><DialogDescription>{t(standalone ? 'reprocessMatch.confirm' : 'reprocessTournament.confirm')}</DialogDescription></DialogHeader>
        {mutation.isError && <p role="alert" className="text-sm text-destructive">{t('reprocessTournament.error')}</p>}
        <DialogFooter><Button variant="outline" disabled={mutation.isPending} onClick={() => setRequestId(null)}>{t('common.close')}</Button><Button disabled={busy || disabled} aria-busy={busy} onClick={() => { if (requestId && !submitting.current && !busy) { submitting.current = true; mutation.mutate(requestId) } }}>{busy && <RefreshCw aria-hidden="true" className="animate-spin" />}{title}</Button></DialogFooter>
      </DialogContent>
    </Dialog>
  </>
}
