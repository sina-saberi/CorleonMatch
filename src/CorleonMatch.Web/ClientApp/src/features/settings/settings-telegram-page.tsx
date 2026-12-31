import { SettingsActionBar } from './settings-action-bar'
import { TelegramSkeleton } from './settings-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { useState, type ReactNode } from 'react'
import { Network, Bell } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { useFeedbackToast } from '@/lib/use-feedback-toast'
import { ApiError } from '@/lib/api'
import type { TelegramSettingsView, TelegramSettingsRequest } from '@/api/generated/models'
import { getGetTelegramSettingsQueryKey, useGetTelegramSettings, useSaveTelegramSettings, useTestTelegramConnection, useSendTelegramTestMessage } from '@/api/generated/telegram-settings/telegram-settings'

function ConfigSection({ title, icon, children, action, expanded = true }: { title: string; icon: ReactNode; children: ReactNode; action?: ReactNode; expanded?: boolean }) {
  return <Card className="gap-0 border ring-0"><CardHeader className="flex flex-row items-center justify-between gap-3"><CardTitle className="flex items-center gap-2">{icon}{title}</CardTitle>{action}</CardHeader>
    <div inert={!expanded} aria-hidden={!expanded} className={`grid transition-[grid-template-rows,opacity] duration-300 ease-in-out motion-reduce:transition-none ${expanded ? 'grid-rows-[1fr] opacity-100' : 'grid-rows-[0fr] opacity-0'}`}>
      <div className="min-h-0 overflow-hidden"><CardContent className="pt-4"><div className="flex w-full min-w-0 flex-col gap-4">{children}</div></CardContent></div>
    </div></Card>
}

function TelegramForm({ config }: { config: TelegramSettingsView }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [draft, setDraft] = useState<TelegramSettingsRequest>({ enabled: config.enabled, proxyEnabled: config.proxyEnabled,
    proxyAddress: config.proxyAddress, announce: config.announce, polls: config.polls, results: config.results, highlights: config.highlights })
  const [dirty, setDirty] = useState(false)
  const validationError = draft.enabled && !config.tokenConfigured ? 'adminSettings.telegramTokenRequired'
    : draft.enabled && !config.chatId ? 'adminSettings.telegramChatRequired'
      : draft.proxyEnabled && !draft.proxyAddress?.trim() ? 'adminSettings.telegramProxyRequired'
        : null
  const feedback = useFeedbackToast()
  const test = useTestTelegramConnection({ mutation: {
    onSuccess: result => feedback.show(result.success ? t('adminSettings.connected') + (result.botName ? ' @' + result.botName : '') : t('adminSettings.telegramTestFailed'), result.success ? 'success' : 'error'),
    onError: () => feedback.show(t('adminSettings.telegramTestFailed'), 'error'),
  } })
  const testMessage = useSendTelegramTestMessage({ mutation: {
    onSuccess: result => feedback.show(t(result.success ? 'adminSettings.messageSent' : 'adminSettings.telegramTestFailed'), result.success ? 'success' : 'error'),
    onError: () => feedback.show(t('adminSettings.telegramTestFailed'), 'error'),
  } })
  const save = useSaveTelegramSettings({ mutation: {
    gcTime: 0,
    onSuccess: result => {
      setDraft({ enabled: result.enabled, proxyEnabled: result.proxyEnabled, proxyAddress: result.proxyAddress,
        announce: result.announce, polls: result.polls, results: result.results, highlights: result.highlights })
      setDirty(false)
      cache.setQueryData(getGetTelegramSettingsQueryKey(), result)
      feedback.show(t('adminSettings.saved'), 'success')
      save.reset()
    },
    onError: error => feedback.show(t(error instanceof ApiError && error.status === 400 ? 'adminSettings.telegramSettingsInvalid' : 'adminSettings.telegramSaveFailed'), 'error'),
  } })
  function update<K extends keyof TelegramSettingsRequest>(key: K, value: TelegramSettingsRequest[K]) {
    setDraft(old => ({ ...old, [key]: value }))
    setDirty(true)
    save.reset()
    test.reset()
    testMessage.reset()
  }
  const proxyField = <div className="flex flex-col gap-2"><Label htmlFor="proxyAddress">{t('adminSettings.proxyUrl')}</Label>
    <Input id="proxyAddress" dir="ltr" value={draft.proxyAddress ?? ''} maxLength={512} disabled={!draft.enabled || !draft.proxyEnabled}
      placeholder="socks5://127.0.0.1:10808" onChange={event => update('proxyAddress', event.target.value || null)} /></div>
  const toggle = (key: 'enabled' | 'proxyEnabled' | 'announce' | 'polls' | 'results' | 'highlights') =>
    <label key={key} className="flex items-center justify-between gap-3 rounded-lg border p-3 text-sm">
      <span>{t(key === 'enabled' ? 'adminSettings.telegramEnabled' : `adminSettings.${key}`)}</span><Switch checked={draft[key]} onChange={event => update(key, event.target.checked)}/></label>
  return <form className="grid min-w-0 items-start gap-x-3 lg:grid-cols-2" onSubmit={event => {
    event.preventDefault()
    if (validationError) feedback.show(t(validationError), 'error')
    else save.mutate({ data: draft })
  }}>
    <div className="lg:col-span-2"><SettingsActionBar actions={<>
      {draft.enabled && <>
        <Button type="button" disabled={dirty || test.isPending || !config.tokenConfigured} variant="outline" onClick={() => test.mutate()}>{t('adminSettings.testConnection')}</Button>
        <Button type="button" disabled={dirty || !config.tokenConfigured || !config.chatId || testMessage.isPending} variant="outline" onClick={() => testMessage.mutate()}>{t('adminSettings.testMessage')}</Button>
      </>}
      <Button type="submit" disabled={!dirty || save.isPending}>{t('adminSettings.save')}</Button>
    </>}><label className="flex items-center gap-3 text-sm"><Switch checked={draft.enabled} onChange={event => update('enabled', event.target.checked)}/>{t('adminSettings.telegramEnabled')}</label></SettingsActionBar></div>
    <div inert={!draft.enabled} aria-hidden={!draft.enabled} className={`grid min-w-0 lg:col-span-2 transition-[grid-template-rows,opacity] duration-300 ease-in-out motion-reduce:transition-none ${draft.enabled ? 'grid-rows-[1fr] opacity-100' : 'grid-rows-[0fr] opacity-0'}`}>
    <div className="min-h-0 overflow-hidden"><div className="grid min-w-0 items-start gap-3 pt-3 lg:grid-cols-2">
    <ConfigSection title={t('adminSettings.proxy')} icon={<Network className="size-5 text-primary"/>} expanded={draft.proxyEnabled} action={<Switch aria-label={t('adminSettings.proxyEnabled')} aria-expanded={draft.proxyEnabled} checked={draft.proxyEnabled} onChange={event => update('proxyEnabled', event.target.checked)}/>}>
      {proxyField}
    </ConfigSection>
    <ConfigSection title={t('adminSettings.announcements')} icon={<Bell className="size-5 text-primary"/>}>
      {(['announce', 'polls', 'results', 'highlights'] as const).map(toggle)}
    </ConfigSection>
    </div></div></div>
    {feedback.viewport}
  </form>
}

export function SettingsTelegramPage() {
  const query = useGetTelegramSettings()
  if (query.isPending) return <TelegramSkeleton />
  if (query.isError) return <ContentState mode="error" onRetry={() => void query.refetch()} />
  return <TelegramForm config={query.data}/>
}
