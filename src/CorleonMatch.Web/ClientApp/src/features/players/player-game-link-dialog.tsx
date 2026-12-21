import { useEffect, useRef, useState } from 'react'
import { Copy, LoaderCircle, RefreshCw } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import type { GameLinkCodeReceipt } from '@/api/generated/models'
import { useGetPlayerProfile } from '@/api/generated/players/players'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { formatDateTime, hasUtcDeadlinePassed } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'

type Props = { playerId: string; receipt?: GameLinkCodeReceipt; pending: boolean; failed: boolean; onGenerate: () => void; onClose: () => void }

export function PlayerGameLinkDialog({ playerId, receipt, pending, failed, onGenerate, onClose }: Props) {
  const { t, i18n } = useTranslation()
  const [copied, setCopied] = useState(false)
  const [manualCopy, setManualCopy] = useState(false)
  const commandInput = useRef<HTMLInputElement>(null)
  const [clock, setClock] = useState(Date.now)
  const profile = useGetPlayerProfile(playerId, { query: { refetchInterval: 3000 } })
  const linked = !!profile.data?.account?.gameIdentity
  useEffect(() => {
    const timer = window.setInterval(() => setClock(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])
  const expiry = receipt ? `${receipt.expiresDate}T${receipt.expiresTime}Z` : undefined
  const expired = !!receipt && hasUtcDeadlinePassed(receipt.expiresDate, receipt.expiresTime, clock)
  const command = receipt ? `!link ${receipt.code}` : ''
  async function copyCommand() {
    try {
      if (navigator.clipboard) {
        await navigator.clipboard.writeText(command)
        setCopied(true)
        setManualCopy(false)
        return
      }
    } catch { /* Older game/LAN browsers can still copy selected text. */ }
    commandInput.current?.focus()
    commandInput.current?.select()
    let success = false
    try { success = document.execCommand('copy') } catch { /* Leave text selected for manual copy. */ }
    setCopied(success)
    setManualCopy(!success)
  }
  return <Dialog open onOpenChange={open => { if (!open && !pending) onClose() }}>
    <DialogContent dir={i18n.dir()} showCloseButton={false}>
      <DialogHeader>
        <DialogTitle className="text-start">{t('gameLinkCode.title')}</DialogTitle>
        <DialogDescription className="text-start">{t('gameLinkCode.description')}</DialogDescription>
      </DialogHeader>
      {linked ? <p role="status" className="text-sm text-primary">{t('gameLinkCode.linked')}</p> : <>
        {pending ? <p role="status" className="flex items-center gap-2 text-sm"><LoaderCircle className="size-4 animate-spin"/>{t('common.loading')}</p> : receipt && <div className="flex flex-col gap-3">
          <label htmlFor="game-link-command" className="text-sm font-medium">{t('gameLinkCode.command')}</label>
          <Input ref={commandInput} id="game-link-command" dir="ltr" readOnly value={command} onFocus={event => event.target.select()} />
          <p role="status" className="text-sm text-muted-foreground">{expired ? t('gameLinkCode.expired') : t('gameLinkCode.expires', { time: formatDateTime(expiry!, resolveLanguage(i18n.resolvedLanguage), 'time') })}</p>
          {!expired && <Button type="button" variant="outline" onClick={() => void copyCommand()}><Copy/>{t(copied ? 'gameLinkCode.copied' : 'gameLinkCode.copy')}</Button>}
          {manualCopy && <p role="status" className="text-xs text-muted-foreground">{t('gameLinkCode.manualCopy')}</p>}
        </div>}
        {failed && <p role="alert" className="text-sm text-destructive">{t('gameLinkCode.failed')}</p>}
      </>}
      <DialogFooter>
        <Button type="button" variant="outline" disabled={pending} onClick={onClose}>{t('common.close')}</Button>
        {!linked && <Button type="button" disabled={pending} onClick={() => {setCopied(false);setManualCopy(false);onGenerate()}}><RefreshCw/>{t('gameLinkCode.regenerate')}</Button>}
      </DialogFooter>
    </DialogContent>
  </Dialog>
}
