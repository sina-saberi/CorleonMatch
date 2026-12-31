import { useTranslation } from 'react-i18next'
import { useEffect, useRef } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Button } from '@/components/ui/button'
import { getGetPlayerProfileQueryKey } from '@/api/generated/players/players'
import { useBeginTelegramLink, useUnlinkTelegram } from '@/api/generated/telegram-link/telegram-link'
import { useFeedbackToast } from '@/lib/use-feedback-toast'

export function TelegramAccountLink({ playerId, linked, autoStart = false }: { playerId: string; linked: boolean; autoStart?: boolean }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [, setParams] = useSearchParams()
  const started = useRef(false)
  const autoOpening = useRef(false)
  const feedback = useFeedbackToast()
  const begin = useBeginTelegramLink({ mutation: { gcTime: 0, retry: false,
    onSuccess: receipt => {
      if (autoOpening.current) {
        const destination = new URL(receipt.url)
        if (destination.protocol === 'https:' && destination.hostname === 't.me') window.location.assign(destination.href)
        else feedback.show(t('profile.telegramLinkFailed'), 'error')
      }
    },
    onError: () => feedback.show(t('profile.telegramLinkFailed'), 'error'),
  } })
  const { mutate: start } = begin
  const refresh = () => cache.invalidateQueries({ queryKey: getGetPlayerProfileQueryKey(playerId) })
  const unlink = useUnlinkTelegram({ mutation: { onSuccess: async () => { begin.reset(); await refresh() }, onError: () => feedback.show(t('profile.telegramLinkFailed'), 'error') } })

  useEffect(() => {
    if (!autoStart || started.current) return
    started.current = true
    setParams(previous => { const next = new URLSearchParams(previous); next.set('section', 'connected'); next.delete('connectTelegram'); return next }, { replace: true })
    if (!linked) { autoOpening.current = true; start() }
  }, [autoStart, linked, setParams, start])

  return <div className="flex flex-wrap items-center gap-2">
    {linked ? <Button type="button" variant="outline" disabled={unlink.isPending} onClick={() => unlink.mutate()}>{t('profile.unlinkTelegram')}</Button> :
      <>
        <Button type="button" variant="outline" disabled={begin.isPending} onClick={() => { autoOpening.current = false; begin.mutate() }}>{t('profile.linkTelegram')}</Button>
        {begin.data && <>
          <Button asChild><a href={begin.data.url} target="_blank" rel="noreferrer">{t('profile.openTelegram')}</a></Button>
          <Button type="button" variant="outline" onClick={() => void refresh()}>{t('profile.refreshTelegram')}</Button>
          <p className="basis-full text-xs text-muted-foreground">{t('profile.telegramLinkHint')}</p>
        </>}
      </>}
    {feedback.viewport}
  </div>
}
