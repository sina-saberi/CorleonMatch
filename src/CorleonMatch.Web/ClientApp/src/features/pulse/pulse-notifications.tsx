import { useEffect, useRef, useState } from 'react'
import { Bell, CheckCheck, Megaphone, Vote } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverHeader, PopoverTitle, PopoverTrigger } from '@/components/ui/popover'
import { Dialog, DialogContent, DialogTitle } from '@/components/ui/dialog'
import { ContentState } from '@/components/organisms/content-state'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { useMarkAllPulsesRead, usePulseAudienceAction, usePulseInbox, usePulseUserDetail } from './pulse-queries'
import { useFeedbackToast } from '@/lib/use-feedback-toast'
import { usePulseUiStore } from './pulse-ui-store'
import { PulseUserPopup } from './pulse-user-popup'

export function PulseNotifications({ userId }: { userId: string }) {
  const { t, i18n } = useTranslation()
  const inbox = usePulseInbox(userId)
  const markAll = useMarkAllPulsesRead()
  const feedback = useFeedbackToast()
  const activeId = usePulseUiStore(state => state.active[userId] ?? null)
  const open = usePulseUiStore(state => state.open)
  const close = usePulseUiStore(state => state.close)
  const detail = usePulseUserDetail(activeId)
  const read = usePulseAudienceAction()
  const { mutate: observe } = read
  const action = usePulseAudienceAction()
  const [params, setParams] = useSearchParams()
  const deepLink = params.get('pulse')
  const [menuOpen, setMenuOpen] = useState(false)
  const trigger = useRef<HTMLButtonElement>(null)
  const observed = useRef(new Set<string>())
  const openedLink = useRef<string | null>(null)
  const latest = inbox.data?.items ?? []
  const active = detail.data ?? [...latest, ...(inbox.data?.automatic ?? [])].find(item => item.id === activeId)
  const automaticId = inbox.data?.automatic[0]?.id
  const unseen = Number(inbox.data?.unseen ?? 0) > 0
  const language = resolveLanguage(i18n.resolvedLanguage)
  useEffect(() => {
    if (deepLink && /^[0-9a-f-]{36}$/i.test(deepLink) && openedLink.current !== deepLink) { openedLink.current = deepLink; open(userId, deepLink); return }
    if (!activeId && !menuOpen && !markAll.isPending && automaticId) open(userId, automaticId)
  }, [activeId, menuOpen, automaticId, open, userId, deepLink, markAll.isPending])
  useEffect(() => {
    if (active && !active.seen && !observed.current.has(active.id)) {
      observed.current.add(active.id)
      observe({ id: active.id, action: 'read' })
    }
  }, [active, observe])
  const closePopup = () => {
    if (deepLink) setParams(previous => { const next = new URLSearchParams(previous); next.delete('pulse'); return next }, { replace: true })
    if (!active) { close(userId); return }
    action.mutate({ id: active.id, action: 'dismiss' }, { onSuccess: () => close(userId) })
  }
  return <>
    <Popover open={menuOpen} onOpenChange={setMenuOpen}>
      <PopoverTrigger asChild><Button ref={trigger} type="button" variant="ghost" size="icon-lg" className="relative" aria-label={t(unseen ? 'pulse.notificationsUnseen' : 'pulse.notifications')} title={t('pulse.notifications')}>
        <Bell className="size-5" aria-hidden="true" />{unseen && <span aria-hidden="true" className="absolute end-1 top-1 size-2 rounded-full bg-info ring-2 ring-card" />}
      </Button></PopoverTrigger>
      <PopoverContent align="end" className="dark max-h-[75dvh] w-80 max-w-[calc(100vw-2rem)] gap-1 overflow-y-auto p-1.5" onCloseAutoFocus={event => { if (activeId) event.preventDefault() }}>
        <PopoverHeader className="flex-row items-center justify-between gap-2 border-b px-3 py-2">
          <PopoverTitle>{t('pulse.latest')}</PopoverTitle>
          <Button type="button" variant="ghost" size="sm" className="shrink-0 gap-1.5 px-2 text-xs" disabled={!unseen || inbox.isError || markAll.isPending} onClick={() => markAll.mutate(undefined, {
            onSuccess: () => feedback.show(t('pulse.allMarkedRead'), 'success'),
            onError: () => feedback.show(t('pulse.operationFailed'), 'error'),
          })}><CheckCheck className="size-4" />{t('pulse.markAllRead')}</Button>
        </PopoverHeader>
        {inbox.isPending ? <ContentState mode="loading" /> : inbox.isError ? <ContentState mode="error" onRetry={() => void inbox.refetch()} /> : latest.length ? latest.map(item => {
          const Icon = item.type === 'poll' ? Vote : Megaphone
          return <button type="button" key={item.id} className="flex w-full items-start gap-3 rounded-lg p-3 text-start outline-none hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring" onClick={() => { open(userId, item.id); setMenuOpen(false) }}>
            <Icon className="mt-0.5 size-4 shrink-0 text-primary" aria-hidden="true" />
            <span className="min-w-0 flex-1"><span className="line-clamp-2 text-sm font-medium"><bdi>{item.title}</bdi></span><span className="mt-1 line-clamp-1 text-xs text-muted-foreground"><bdi>{item.summaryText}</bdi></span><span className="mt-1 block text-xs text-muted-foreground tabular-nums">{formatDateTime(`${item.date}T${item.time}Z`, language, 'dateTime')}</span></span>
            {!item.seen && <><span aria-hidden="true" className="mt-1 size-2 shrink-0 rounded-full bg-info" /><span className="sr-only">{t('pulse.unseen')}</span></>}
          </button>
        }) : <p className="px-3 py-6 text-center text-sm text-muted-foreground">{t('pulse.noUpdates')}</p>}
      </PopoverContent>
    </Popover>
    {activeId && active && <PulseUserPopup pulse={active} answerId={active.answerId ?? undefined} pending={action.isPending} error={action.isError || read.isError} onAnswer={optionId => action.mutate({ id: active.id, action: 'vote', optionId })} onClose={closePopup} onCloseAutoFocus={event => { event.preventDefault(); trigger.current?.focus() }} />}
    {activeId && !active && <Dialog open onOpenChange={value => { if (!value) closePopup() }}><DialogContent showCloseButton={false} aria-describedby={undefined}><DialogTitle>{t('pulse.title')}</DialogTitle><ContentState mode={detail.isError ? 'error' : 'loading'} onRetry={detail.isError ? () => void detail.refetch() : undefined} /><Button onClick={closePopup}>{t('common.close')}</Button></DialogContent></Dialog>}
    {feedback.viewport}
  </>
}
