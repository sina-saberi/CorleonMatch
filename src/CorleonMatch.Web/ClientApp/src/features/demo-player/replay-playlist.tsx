import { DropdownMenu } from 'radix-ui'
import { Check, ListVideo } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { TournamentReplay } from '@/api/generated/models'
import { Button } from '@/components/ui/button'

export function ReplayPlaylist({ replays, captureId, onSelect }: {
  replays: TournamentReplay[]
  captureId: string
  onSelect: (replay: TournamentReplay) => void
}) {
  const { t } = useTranslation()
  return <DropdownMenu.Root>
    <DropdownMenu.Trigger asChild>
      <Button variant="outline" size="icon" aria-label={t('demoPlayer.chooseReplay')} title={t('demoPlayer.chooseReplay')}><ListVideo /></Button>
    </DropdownMenu.Trigger>
    <DropdownMenu.Content side="top" align="end" sideOffset={8}
      className="z-50 max-h-72 min-w-48 overflow-y-auto rounded-lg border bg-popover p-1 text-popover-foreground shadow-lg">
      {[...replays].sort((a, b) => Number(a.mapIndex) - Number(b.mapIndex)).map(replay =>
        <DropdownMenu.Item key={replay.captureId} disabled={replay.captureId === captureId}
          onSelect={() => onSelect(replay)}
          className="flex cursor-pointer items-center justify-between gap-3 rounded-md px-3 py-2 text-sm outline-none data-[highlighted]:bg-accent data-[disabled]:cursor-default data-[disabled]:text-primary">
          <span>{replay.mapName}</span>
          {replay.captureId === captureId && <Check className="size-4" />}
        </DropdownMenu.Item>)}
    </DropdownMenu.Content>
  </DropdownMenu.Root>
}
