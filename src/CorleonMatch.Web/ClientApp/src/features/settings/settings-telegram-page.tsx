import { SettingsActionBar } from './settings-action-bar'
import { TelegramSkeleton } from './settings-skeleton'
import { ContentState } from '@/components/organisms/content-state'
import { useState, type ReactNode } from 'react'
import { Bot, Network, Bell, ShieldCheck } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { useFeedbackToast } from '@/components/ui/feedback-toast'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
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
  const [draft, setDraft] = useState<TelegramSettingsRequest>({ ...config, botToken: null, clearToken: false })
  const [tokenConfigured, setTokenConfigured] = useState(config.tokenConfigured)
  const [dirty, setDirty] = useState(false)
  const [saved, setSaved] = useState(false)
  const [submitted, setSubmitted] = useState(false)
  const hasToken = tokenConfigured || Boolean(draft.botToken?.trim())
  const validationError = draft.enabled && !hasToken ? 'adminSettings.telegramTokenRequired'
    : (draft.enabled || draft.topicId) && !draft.chatId?.trim() ? 'adminSettings.telegramChatRequired'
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
      <Input id={key} dir="ltr" value={draft[key] ?? ''} maxLength={key === 'proxyAddress' ? 512 : 24} disabled={!draft.enabled || (key === 'proxyAddress' && !draft.proxyEnabled)}
        placeholder={key === 'proxyAddress' ? 'socks5://127.0.0.1:10808' : key === 'chatId' ? '-100…' : ''}
        pattern={key === 'chatId' ? '-?[0-9]+' : key === 'topicId' ? '[0-9]+' : undefined} onChange={event => update(key, event.target.value || null)}/></div>
  const toggle = (key: 'enabled' | 'proxyEnabled' | 'announce' | 'polls' | 'results' | 'highlights') =>
    <label key={key} className="flex items-center justify-between gap-3 rounded-lg border p-3 text-sm">
      <span>{t(key === 'enabled' ? 'adminSettings.telegramEnabled' : `adminSettings.${key}`)}</span><Switch checked={draft[key]} onChange={event => update(key, event.target.checked)}/></label>
  return <form className="grid min-w-0 items-start gap-x-3 lg:grid-cols-2" onSubmit={event => {
    event.preventDefault()
    setSubmitted(true)
    if (!validationError) save.mutate({ data: draft })
  }}>
    <div className="lg:col-span-2"><SettingsActionBar actions={<>
      {saved && <span role="status" className="text-sm text-emerald-400">{t('adminSettings.saved')}</span>}
      {submitted && validationError && <span role="alert" className="text-sm text-destructive">{t(validationError)}</span>}
      {save.isError && <span role="alert" className="text-sm text-destructive">{t(save.error instanceof ApiError && save.error.status === 400 ? 'adminSettings.telegramSettingsInvalid' : 'adminSettings.telegramSaveFailed')}</span>}
      <Button type="submit" disabled={!dirty || save.isPending}>{t('adminSettings.save')}</Button>
    </>}><label className="flex items-center gap-3 text-sm"><Switch checked={draft.enabled} onChange={event => update('enabled', event.target.checked)}/>{t('adminSettings.telegramEnabled')}</label></SettingsActionBar></div>
    <div inert={!draft.enabled} aria-hidden={!draft.enabled} className={`grid min-w-0 lg:col-span-2 transition-[grid-template-rows,opacity] duration-300 ease-in-out motion-reduce:transition-none ${draft.enabled ? 'grid-rows-[1fr] opacity-100' : 'grid-rows-[0fr] opacity-0'}`}>
    <div className="min-h-0 overflow-hidden"><div className="grid min-w-0 items-start gap-3 pt-3 lg:grid-cols-2">
    <div className="flex min-w-0 flex-col gap-3">
    <ConfigSection title={t('adminSettings.group')} icon={<Bot className="size-5 text-primary"/>}>
      <Label htmlFor="bot-token">{t('adminSettings.token')}</Label>
      <div className="relative">
        <Input id="bot-token" className="pe-10" type="password" autoComplete="new-password" maxLength={150} placeholder={tokenConfigured ? '••••••••••••••••' : undefined} value={draft.botToken ?? ''} onChange={event => update('botToken', event.target.value || null)}/>
        <TooltipProvider><Tooltip><TooltipTrigger asChild><button type="button" className="absolute end-2 top-1/2 grid size-6 -translate-y-1/2 place-items-center rounded text-muted-foreground hover:text-foreground focus-visible:outline-ring" aria-label={t(tokenConfigured ? 'adminSettings.tokenConfigured' : 'adminSettings.tokenHint')}><ShieldCheck className="size-4"/></button></TooltipTrigger><TooltipContent>{t(tokenConfigured ? 'adminSettings.tokenConfigured' : 'adminSettings.tokenHint')}</TooltipContent></Tooltip></TooltipProvider>
      </div>
      {field('chatId')}{field('topicId')}
      <div className="flex flex-wrap items-center gap-2"><Button type="button" disabled={dirty || test.isPending || !tokenConfigured} variant="outline" onClick={() => test.mutate()}>{t('adminSettings.testConnection')}</Button>
        <Button type="button" disabled={dirty || !tokenConfigured || !draft.chatId || testMessage.isPending} variant="outline" onClick={() => testMessage.mutate()}>{t('adminSettings.testMessage')}</Button>
      </div>
    </ConfigSection>
    </div>
    <div className="flex min-w-0 flex-col gap-3">
    <ConfigSection title={t('adminSettings.proxy')} icon={<Network className="size-5 text-primary"/>} expanded={draft.proxyEnabled} action={<Switch aria-label={t('adminSettings.proxyEnabled')} aria-expanded={draft.proxyEnabled} checked={draft.proxyEnabled} onChange={event => update('proxyEnabled', event.target.checked)}/>}>
      {field('proxyAddress')}
    </ConfigSection>
    <ConfigSection title={t('adminSettings.announcements')} icon={<Bell className="size-5 text-primary"/>}>
      {(['announce', 'polls', 'results', 'highlights'] as const).map(toggle)}
    </ConfigSection>
    </div>
    </div></div></div>
    {feedback.viewport}
  </form>
}

export function SettingsTelegramPage() {
  const { t } = useTranslation()
  const query = useGetTelegramSettings()
  if (query.isPending) return <TelegramSkeleton />
  if (query.isError) return <ContentState mode="error" onRetry={() => void query.refetch()} />
  return <TelegramForm config={query.data}/>
}
