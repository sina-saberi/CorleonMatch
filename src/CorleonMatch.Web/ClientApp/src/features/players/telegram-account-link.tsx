import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { Button } from '@/components/ui/button'
import { getGetPlayerProfileQueryKey } from '@/api/generated/players/players'
import { useBeginTelegramLink, useUnlinkTelegram } from '@/api/generated/telegram-link/telegram-link'

export function TelegramAccountLink({ playerId, linked }: { playerId: string; linked: boolean }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const begin = useBeginTelegramLink({ mutation: { gcTime: 0 } })
  const refresh = () => cache.invalidateQueries({ queryKey: getGetPlayerProfileQueryKey(playerId) })
  const unlink = useUnlinkTelegram({ mutation: { onSuccess: async () => { begin.reset(); await refresh() } } })

  return <div className="flex flex-wrap items-center gap-2">
    {linked ? <Button type="button" variant="outline" disabled={unlink.isPending} onClick={() => unlink.mutate()}>{t('profile.unlinkTelegram')}</Button> :
      <>
        <Button type="button" variant="outline" disabled={begin.isPending} onClick={() => begin.mutate()}>{t('profile.linkTelegram')}</Button>
        {begin.data && <>
          <Button asChild><a href={begin.data.url} target="_blank" rel="noreferrer">{t('profile.openTelegram')}</a></Button>
          <Button type="button" variant="outline" onClick={() => void refresh()}>{t('profile.refreshTelegram')}</Button>
          <p className="basis-full text-xs text-muted-foreground">{t('profile.telegramLinkHint')}</p>
        </>}
      </>}
    {(begin.isError || unlink.isError) && <p role="alert" className="basis-full text-xs text-destructive">{t('profile.telegramLinkFailed')}</p>}
  </div>
}
