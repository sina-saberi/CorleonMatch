import { TelegramSkeleton } from './settings-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { useState, type ReactNode } from 'react'
import { Bot, Send, Network, Bell, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ApiError } from '@/lib/api'
import type { TelegramSettingsView, TelegramSettingsRequest } from '@/api/generated/models'
import { getGetTelegramSettingsQueryKey, useGetTelegramSettings, useSaveTelegramSettings, useTestTelegramConnection, useSendTelegramTestMessage } from '@/api/generated/telegram-settings/telegram-settings'

function ConfigSection({ title, icon, children }: { title: string; icon: ReactNode; children: ReactNode }) {
  return <Card className="border ring-0"><CardHeader><CardTitle className="flex items-center gap-2">{icon}{title}</CardTitle></CardHeader>
    <CardContent><div className="flex w-full min-w-0 flex-col gap-4">{children}</div></CardContent></Card>
}

function TelegramForm({ config }: { config: TelegramSettingsView }) {
  const { t } = useTranslation()
  const cache = useQueryClient()
  const [draft, setDraft] = useState<TelegramSettingsRequest>({ ...config, botToken: null, clearToken: false })
  const [tokenConfigured, setTokenConfigured] = useState(config.tokenConfigured)
  const [dirty, setDirty] = useState(false)
  const [saved, setSaved] = useState(false)
  const [submitted, setSubmitted] = useState(false)
  const hasToken = !draft.clearToken && (tokenConfigured || Boolean(draft.botToken?.trim()))
  const validationError = draft.enabled && !hasToken ? 'adminSettings.telegramTokenRequired'
    : (draft.enabled || draft.topicId) && !draft.chatId?.trim() ? 'adminSettings.telegramChatRequired'
      : draft.proxyEnabled && !draft.proxyAddress?.trim() ? 'adminSettings.telegramProxyRequired'
        : null
  const test = useTestTelegramConnection()
  const testMessage = useSendTelegramTestMessage()
  const save = useSaveTelegramSettings({ mutation: {
    gcTime: 0,
    onSuccess: result => {
      setDraft({ ...result, botToken: null, clearToken: false })
      setTokenConfigured(result.tokenConfigured)
      setDirty(false)
      setSaved(true)
      cache.setQueryData(getGetTelegramSettingsQueryKey(), result)
      save.reset()
    },
  } })
  function update<K extends keyof TelegramSettingsRequest>(key: K, value: TelegramSettingsRequest[K]) {
    setDraft(old => ({ ...old, [key]: value }))
    setDirty(true)
    setSaved(false)
    setSubmitted(false)
    save.reset()
    test.reset()
    testMessage.reset()
  }
  const field = (key: 'chatId' | 'topicId' | 'proxyAddress') =>
    <div className="flex flex-col gap-2"><Label htmlFor={key}>{t(key === 'proxyAddress' ? 'adminSettings.proxyUrl' : `adminSettings.${key}`)}</Label>
      <Input id={key} dir="ltr" value={draft[key] ?? ''} maxLength={key === 'proxyAddress' ? 512 : 24} disabled={key === 'proxyAddress' && !draft.proxyEnabled}
        placeholder={key === 'proxyAddress' ? 'socks5://127.0.0.1:10808' : key === 'chatId' ? '-100…' : ''}
        pattern={key === 'chatId' ? '-?[0-9]+' : key === 'topicId' ? '[0-9]+' : undefined} onChange={event => update(key, event.target.value || null)}/></div>
  const toggle = (key: 'enabled' | 'proxyEnabled' | 'announce' | 'polls' | 'results' | 'highlights' | 'clearToken') =>
    <label key={key} className="flex items-center justify-between gap-3 rounded-lg border p-3 text-sm">
      <span>{t(key === 'enabled' ? 'adminSettings.telegramEnabled' : `adminSettings.${key}`)}</span><input type="checkbox" className="size-4 shrink-0 accent-primary" checked={draft[key]} onChange={event => update(key, event.target.checked)}/></label>
  return <form className="grid min-w-0 items-stretch gap-3 lg:grid-cols-2" onSubmit={event => {
    event.preventDefault()
    setSubmitted(true)
    if (!validationError) save.mutate({ data: draft })
  }}>
    <ConfigSection title={t('adminSettings.bot')} icon={<Bot className="size-5 text-primary"/>}>
      {toggle('enabled')}
      <Label htmlFor="bot-token">{t('adminSettings.token')}</Label>
      <Input id="bot-token" type="password" autoComplete="new-password" maxLength={150} disabled={draft.clearToken} placeholder={tokenConfigured ? '••••••••••••••••' : undefined} value={draft.botToken ?? ''} onChange={event => update('botToken', event.target.value || null)}/>
      <p className="flex items-center gap-2 text-xs text-muted-foreground"><ShieldCheck className="size-4 shrink-0"/>{t(tokenConfigured ? 'adminSettings.tokenConfigured' : 'adminSettings.tokenHint')}</p>
      {tokenConfigured && toggle('clearToken')}
      <div className="flex flex-wrap items-center gap-2"><Button type="button" disabled={dirty || test.isPending || !tokenConfigured} variant="outline" onClick={() => test.mutate()}>{t('adminSettings.testConnection')}</Button>
        {test.data?.success && <span role="status" className="text-sm text-emerald-400">{t('adminSettings.connected')} {test.data.botName && '@' + test.data.botName}</span>}
        {(test.isError || test.data?.success === false) && <span role="alert" className="text-sm text-destructive">{t('adminSettings.telegramTestFailed')}</span>}</div>
    </ConfigSection>
    <ConfigSection title={t('adminSettings.group')} icon={<Send className="size-5 text-primary"/>}>
      {field('chatId')}{field('topicId')}
      <div className="flex flex-wrap items-center gap-2"><Button type="button" disabled={dirty || !tokenConfigured || !draft.chatId || testMessage.isPending} variant="outline" onClick={() => testMessage.mutate()}>{t('adminSettings.testMessage')}</Button>
        {testMessage.data?.success && <span role="status" className="text-sm text-emerald-400">{t('adminSettings.messageSent')}</span>}
        {(testMessage.isError || testMessage.data?.success === false) && <span role="alert" className="text-sm text-destructive">{t('adminSettings.telegramTestFailed')}</span>}</div>
    </ConfigSection>
    <ConfigSection title={t('adminSettings.proxy')} icon={<Network className="size-5 text-primary"/>}>
      {toggle('proxyEnabled')}{field('proxyAddress')}
    </ConfigSection>
    <ConfigSection title={t('adminSettings.announcements')} icon={<Bell className="size-5 text-primary"/>}>
      {(['announce', 'polls', 'results', 'highlights'] as const).map(toggle)}
    </ConfigSection>
    <div className="flex flex-wrap items-center justify-end gap-3 lg:col-span-2">
      {saved && <span role="status" className="text-sm text-emerald-400">{t('adminSettings.saved')}</span>}
      {submitted && validationError && <span role="alert" className="text-sm text-destructive">{t(validationError)}</span>}
      {save.isError && <span role="alert" className="text-sm text-destructive">{t(save.error instanceof ApiError && save.error.status === 400 ? 'adminSettings.telegramSettingsInvalid' : 'adminSettings.telegramSaveFailed')}</span>}
      <Button type="submit" disabled={!dirty || save.isPending}>{t('adminSettings.save')}</Button>
    </div>
  </form>
}

export function SettingsTelegramPage() {
  const { t } = useTranslation()
  const query = useGetTelegramSettings()
  if (query.isPending) return <TelegramSkeleton />
  if (query.isError) return <ContentState mode="error" onRetry={() => void query.refetch()} />
  return <TelegramForm config={query.data}/>
}
