import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useGetTournamentCatalog } from '@/api/generated/tournament-administration/tournament-administration'
import { useGetTournamentReplays } from '@/api/generated/tournament-replays/tournament-replays'
import type { TournamentReplay } from '@/api/generated/models'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { formatDateTime } from '@/lib/date-time'

export function ReplayPickerDialog({ open, onOpenChange, tournamentId: initialTournament, onSelect }: {
  open: boolean
  onOpenChange: (open: boolean) => void
  tournamentId: string
  onSelect: (tournamentId: string, replay: TournamentReplay) => void
}) {
  const { t, i18n } = useTranslation()
  const [selected, setSelected] = useState(initialTournament)
  const tournamentId = selected || initialTournament
  const catalog = useGetTournamentCatalog({ query: { enabled: open, retry: false } })
  const replays = useGetTournamentReplays(tournamentId, { query: { enabled: open && !!tournamentId, retry: false } })
  return <Dialog open={open} onOpenChange={onOpenChange}>
    <DialogContent>
      <DialogHeader>
        <DialogTitle>{t('demoPlayer.chooseReplay')}</DialogTitle>
        <DialogDescription>{t('demoPlayer.chooseReplayHelp')}</DialogDescription>
      </DialogHeader>
      <Select value={tournamentId} onValueChange={setSelected}>
        <SelectTrigger className="w-full" aria-label={t('demoPlayer.tournament')}><SelectValue placeholder={t('demoPlayer.tournament')} /></SelectTrigger>
        <SelectContent>{catalog.data?.map(item => <SelectItem key={item.id} value={item.id}>{item.name}</SelectItem>)}</SelectContent>
      </Select>
      {(catalog.isError || replays.isError) && <p role="alert" className="text-sm text-destructive">{t('common.connectionError')}</p>}
      {catalog.isLoading || replays.isLoading ? <p role="status" className="text-sm text-muted-foreground">{t('demoPlayer.loadingReplay')}</p>
        : tournamentId && <div className="max-h-80 space-y-2 overflow-y-auto">
          {replays.data?.replays.length ? replays.data.replays.map(replay => <Button key={replay.captureId}
            className="h-auto w-full justify-between gap-3 text-start" variant="outline"
            onClick={() => { onSelect(tournamentId, replay); onOpenChange(false) }}>
            <span>{replay.mapName}</span>
            <span className="text-xs tabular-nums text-muted-foreground">{formatNumber(Number(replay.mapIndex) + 1, resolveLanguage(i18n.resolvedLanguage))} · {formatDateTime(replay.createdDate + 'T' + replay.createdTime + 'Z', resolveLanguage(i18n.resolvedLanguage), 'dateTime')}</span>
          </Button>) : !replays.isError && <p className="text-sm text-muted-foreground">{t('demoPlayer.noReplays')}</p>}
        </div>}
    </DialogContent>
  </Dialog>
}
