import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { LanguageSwitcher } from '@/components/molecules/language-switcher'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { CalendarDays, Download, LogOut } from 'lucide-react'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { assets } from '@/constants/assets'
import { AgentDownloadMenu } from '@/components/molecules/agent-download-menu'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'

type AppHeaderProps = {
  name: string
  avatarUrl?: string
  signingOut: boolean
  onSignOut: () => void
  pulseAction?: ReactNode
}

export function AppHeader({ name, avatarUrl, signingOut, onSignOut, pulseAction }: AppHeaderProps) {
  const { t, i18n } = useTranslation()
  const [now, setNow] = useState(() => Date.now())
  const [accountOpen, setAccountOpen] = useState(false)
  const [downloadOpen, setDownloadOpen] = useState(false)
  const avatarButton = useRef<HTMLButtonElement>(null)
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 60_000)
    return () => window.clearInterval(timer)
  }, [])
  const date = formatDateTime(now, resolveLanguage(i18n.resolvedLanguage))

  return (
    <header className="flex h-12 shrink-0 items-center justify-between gap-2 border-b bg-card px-3 sm:px-5">
      <Link to="/" className="rounded-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring lg:hidden"><img src={assets.logo} alt="CorleonMatch" className="h-10 w-20 object-contain" /></Link>
      <div className="hidden min-w-0 items-center gap-2 text-xs text-muted-foreground lg:flex">
        <CalendarDays className="size-4" aria-hidden="true" />
        <span>{date}</span>
      </div>
      <div className="flex min-w-0 items-center gap-2">
        <AgentDownloadMenu open={downloadOpen} onOpenChange={setDownloadOpen}
          trigger={<Button variant="ghost" className="hidden" aria-label={t('agentRelease.download')}><Download aria-hidden="true" />{t('agentRelease.download')}</Button>}
          onCloseAutoFocus={event => { event.preventDefault(); avatarButton.current?.focus() }} />
        {pulseAction}
        <Popover open={accountOpen} onOpenChange={setAccountOpen}>
          <PopoverTrigger asChild><Button ref={avatarButton} size="icon-lg" variant="ghost" className="rounded-full" aria-label={t('navigation.profile')} title={t('navigation.profile')}><PlayerAvatar name={name} src={avatarUrl} className="size-8 border-primary/40 bg-primary/10 text-xs text-primary" /></Button></PopoverTrigger>
          <PopoverContent align="end" className="dark w-64 p-1.5" onCloseAutoFocus={event => { if (downloadOpen) event.preventDefault() }}>
            <Link to="/players/me/settings?section=personal" onClick={() => setAccountOpen(false)} className="flex items-center gap-3 rounded-lg border-b px-3 py-3 hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring">
              <PlayerAvatar name={name} src={avatarUrl} className="size-9 border-primary/40 bg-primary/10 text-primary" />
              <span className="min-w-0 text-sm font-medium wrap-break-word"><bdi>{name}</bdi></span>
            </Link>
            <LanguageSwitcher expanded />
            <Button variant="ghost" className="w-full justify-start" onClick={() => { setAccountOpen(false); setDownloadOpen(true) }}><Download />{t('agentRelease.download')}</Button>
            <div className="border-t pt-1.5"><Button variant="ghost" className="w-full justify-start text-destructive hover:text-destructive" onClick={() => { setAccountOpen(false); onSignOut() }} disabled={signingOut}><LogOut />{t(signingOut ? 'header.signingOut' : 'header.signOut')}</Button></div>
          </PopoverContent>
        </Popover>
      </div>
    </header>
  )
}
