import { useEffect, useRef, useState } from 'react'
import { Bell, Megaphone, Vote } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverHeader, PopoverTitle, PopoverTrigger } from '@/components/ui/popover'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { usePulsePreviewStore } from './pulse-preview-store'
import { automaticPulse, emptyPulseAudience, publishedPulses, usePulseAudienceStore } from './pulse-audience-store'
import { summaryText } from './pulse-summary'
import { PulseUserPopup } from './pulse-user-popup'

export function PulseNotifications({ userId }: { userId: string }) {
  const { t, i18n } = useTranslation()
  const items = usePulsePreviewStore(state => state.items)
  const audience = usePulseAudienceStore(state => state.users[userId] ?? emptyPulseAudience)
  const openPulse = usePulseAudienceStore(state => state.openPulse)
  const activeId = usePulseAudienceStore(state => state.activePulseIds[userId] ?? null)
  const dismiss = usePulseAudienceStore(state => state.dismiss)
  const selectAnswer = usePulseAudienceStore(state => state.selectAnswer)
  const [menuOpen, setMenuOpen] = useState(false)
  const trigger = useRef<HTMLButtonElement>(null)
  const published = publishedPulses(items)
  const latest = published.slice(0, 5)
  const unseen = latest.some(item => !audience[item.id]?.seen)
  const active = published.find(item => item.id === activeId)
  const automaticId = automaticPulse(published, audience)?.id
  const language = resolveLanguage(i18n.resolvedLanguage)
  useEffect(() => {
    if (activeId) {
      if (!active) dismiss(userId, activeId)
      return
    }
    if (!menuOpen && automaticId) {
      openPulse(userId, automaticId)
    }
  }, [activeId, active, menuOpen, automaticId, openPulse, dismiss, userId])

  return <>
    <Popover open={menuOpen} onOpenChange={setMenuOpen}>
      <PopoverTrigger asChild><Button ref={trigger} type="button" variant="ghost" size="icon-lg" className="relative" aria-label={t(unseen ? 'pulse.notificationsUnseen' : 'pulse.notifications')} title={t('pulse.notifications')}>
        <Bell className="size-5" aria-hidden="true" />
        {unseen && <span aria-hidden="true" className="absolute end-1 top-1 size-2 rounded-full bg-info ring-2 ring-card" />}
      </Button></PopoverTrigger>
      <PopoverContent align="end" className="dark max-h-[75dvh] w-80 max-w-[calc(100vw-2rem)] gap-1 overflow-y-auto p-1.5" onCloseAutoFocus={event => { if (activeId) event.preventDefault() }}>
        <PopoverHeader className="border-b px-3 py-2"><PopoverTitle>{t('pulse.latest')}</PopoverTitle></PopoverHeader>
        {latest.length ? latest.map(item => {
          const Icon = item.type === 'poll' ? Vote : Megaphone
          const unread = !audience[item.id]?.seen
          return <button type="button" key={item.id} className="flex w-full items-start gap-3 rounded-lg p-3 text-start outline-none hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring" onClick={() => { openPulse(userId, item.id); setMenuOpen(false) }}>
            <Icon className="mt-0.5 size-4 shrink-0 text-primary" aria-hidden="true" />
            <span className="min-w-0 flex-1"><span className="line-clamp-2 text-sm font-medium"><bdi>{item.title}</bdi></span><span className="mt-1 line-clamp-1 text-xs text-muted-foreground"><bdi>{summaryText(item.summary)}</bdi></span><span className="mt-1 block text-xs text-muted-foreground tabular-nums">{formatDateTime(`${item.date}T${item.time}Z`, language, 'dateTime')}</span></span>
            {unread && <><span aria-hidden="true" className="mt-1 size-2 shrink-0 rounded-full bg-info" /><span className="sr-only">{t('pulse.unseen')}</span></>}
          </button>
        }) : <p className="px-3 py-6 text-center text-sm text-muted-foreground">{t('pulse.noUpdates')}</p>}
      </PopoverContent>
    </Popover>
    {active && <PulseUserPopup pulse={active} answerId={audience[active.id]?.answerId} onAnswer={answerId => selectAnswer(userId, active, answerId)} onClose={() => dismiss(userId, active.id)} onCloseAutoFocus={event => { event.preventDefault(); trigger.current?.focus() }} />}
  </>
}
