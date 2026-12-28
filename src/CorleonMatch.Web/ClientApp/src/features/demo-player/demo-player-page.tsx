import { ArrowLeft } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { SpectatorViewport } from './spectator-viewport'
import { SpectatorEventFeed } from './spectator-event-feed'
import { PlaybackControls } from './playback-controls'
import { SpectatorSidebar } from './spectator-sidebar'
import { previewPlayers, previewEvents, previewFeed } from './preview-data'

export function DemoPlayerPage() {
  const { t } = useTranslation()

  return <div className="flex min-w-0 flex-col gap-4 xl:h-full xl:min-h-[460px]">
    <Button asChild variant="ghost" className="w-fit shrink-0">
      <Link to="/tournaments"><ArrowLeft className="rtl:rotate-180" />{t('tournaments.back')}</Link>
    </Button>
    <h1 className="shrink-0 text-2xl font-bold">{t('demoPlayer.title')}</h1>
    <div className="grid min-w-0 gap-4 xl:min-h-0 xl:flex-1 xl:grid-rows-[minmax(0,1fr)] xl:grid-cols-[minmax(0,1fr)_20rem]">
      <div className="flex min-h-0 min-w-0 flex-col gap-4">
        <SpectatorViewport overlay={<SpectatorEventFeed events={previewFeed} preview />} />
        <PlaybackControls />
      </div>
      <SpectatorSidebar players={previewPlayers} events={previewEvents} mapName="de_dust2" tournamentName="Preview tournament (mock)" score="7 : 6" />
    </div>
  </div>
}