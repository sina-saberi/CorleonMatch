import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Archive, ArchiveRestore, ChevronLeft, ChevronRight } from 'lucide-react'
import { useQueryClient } from '@tanstack/react-query'
import type { ArchivedSession } from '@/api/generated/models'
import { useGetArchivedSessions } from '@/api/generated/session-archive/session-archive'
import { useApplyTournamentAction } from '@/api/generated/tournament-administration/tournament-administration'
import { ContentState } from '@/components/organisms/content-state'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { matchKindLabel } from '@/features/casual-matches/casual-match-labels'
import { refreshSessionVisibility } from '@/features/tournaments/session-visibility'

export function SettingsArchivePage() {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [offsets, setOffsets] = useState<number[]>([])
  const [selected, setSelected] = useState<ArchivedSession | null>(null)
  const archive = useGetArchivedSessions({ skip: offsets.at(-1) ?? 0 })
  const restore = useApplyTournamentAction({ mutation: {
    retry: false,
    onSuccess: async () => {
      setSelected(null)
      if (archive.data?.items.length === 1 && offsets.length) setOffsets(previous => previous.slice(0, -1))
      await refreshSessionVisibility(cache)
    },
    onError: () => { void archive.refetch() },
  } })

  return (
    <Card className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center gap-2"><Archive className="size-5 text-primary" />{t('sessionArchive.title')}</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {archive.isPending && <ContentState mode="loading" message={t('common.loading')} />}
        {archive.isError && <ContentState mode="error" message={t('common.connectionError')} onRetry={() => void archive.refetch()} />}
        {archive.isSuccess && !archive.data.items.length && <ContentState message={t('sessionArchive.empty')} />}
        {archive.isSuccess && archive.data.items.length > 0 && (
          <ul className="divide-y rounded-lg border">
            {archive.data.items.map(item => (
              <li key={item.id} className="flex flex-wrap items-center justify-between gap-3 p-3">
                <div className="min-w-0 flex-1">
                  <p className="wrap-anywhere text-sm font-medium"><bdi>{item.name}</bdi></p>
                  <p className="wrap-anywhere text-xs text-muted-foreground">
                    {t(item.kind === 0 ? 'sessionArchive.tournament' : matchKindLabel(item.kind))} · <bdi>{item.maps.join(', ')}</bdi>
                  </p>
                </div>
                <Button type="button" size="sm" variant="outline" disabled={restore.isPending}
                  onClick={() => { restore.reset(); setSelected(item) }}>
                  <ArchiveRestore className="size-4" />{t('sessionArchive.restore')}
                </Button>
              </li>
            ))}
          </ul>
        )}
        {(offsets.length > 0 || archive.data?.nextSkip != null) && <div className="flex justify-end gap-2">
          <Button type="button" variant="outline" size="sm" disabled={!offsets.length || restore.isPending}
            onClick={() => setOffsets(previous => previous.slice(0, -1))}>
            <ChevronLeft className="rtl:rotate-180" />{t('adminSettings.previous')}
          </Button>
          <Button type="button" variant="outline" size="sm" disabled={archive.data?.nextSkip == null || restore.isPending}
            onClick={() => { const next = archive.data?.nextSkip; if (next != null) setOffsets(previous => [...previous, Number(next)]) }}>
            {t('adminSettings.next')}<ChevronRight className="rtl:rotate-180" />
          </Button>
        </div>}
      </CardContent>
      <Dialog open={!!selected} onOpenChange={open => { if (!open && !restore.isPending) setSelected(null) }}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>{t('sessionArchive.restore')}</DialogTitle>
            <DialogDescription>{t('sessionArchive.confirm', { name: selected?.name ?? '' })}</DialogDescription>
          </DialogHeader>
          {restore.isError && <p role="alert" className="text-sm text-destructive">{t('sessionArchive.failed')}</p>}
          <DialogFooter>
            <Button type="button" variant="outline" disabled={restore.isPending} onClick={() => setSelected(null)}>{t('common.close')}</Button>
            <Button type="button" disabled={!selected || restore.isPending} onClick={() => selected && restore.mutate({
              id: selected.id, data: { id: selected.id, expectedVersion: selected.version, action: 'restore' },
            })}>{t('sessionArchive.restore')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </Card>
  )
}
