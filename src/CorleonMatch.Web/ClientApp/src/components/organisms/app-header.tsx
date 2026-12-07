import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { LanguageSwitcher } from '@/components/molecules/language-switcher'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { Bell, CalendarDays, LogOut, Mail, UserRound } from 'lucide-react'
import { assets } from '@/constants/assets'
import { Button } from '@/components/ui/button'

type AppHeaderProps = {
  name: string
  signingOut: boolean
  onSignOut: () => void
}

export function AppHeader({ name, signingOut, onSignOut }: AppHeaderProps) {
  const { t, i18n } = useTranslation()
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 60_000)
    return () => window.clearInterval(timer)
  }, [])
  const date = formatDateTime(now, resolveLanguage(i18n.resolvedLanguage))

  return (
    <header className="flex h-16 shrink-0 items-center justify-between gap-2 border-b bg-card px-3 sm:px-5">
      <div className="flex min-w-0 items-center gap-3">
        <img src={assets.logo} alt="CorleonMatch" className="h-12 w-20 shrink-0 object-contain lg:hidden" />
        <div className="hidden items-center gap-2 text-sm text-muted-foreground lg:flex">
          <CalendarDays className="size-4" aria-hidden="true" />
          <span>{date}</span>
        </div>
      </div>
      <div className="flex min-w-0 items-center gap-2 sm:gap-3">
        <LanguageSwitcher />
        <Button size="icon-lg" variant="ghost" disabled aria-label={t('header.notifications')}><Bell /></Button>
        <Button size="icon-lg" variant="ghost" className="hidden sm:inline-flex" disabled aria-label={t('header.messages')}><Mail /></Button>
        <div aria-hidden="true" className="h-9 w-px shrink-0 bg-border" />
        <Link to="/players/me/settings?section=personal" aria-label={t('navigation.profile')} className="flex min-w-0 items-center gap-2 rounded-lg px-2 py-1 transition-colors hover:bg-white/8 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary">
          <div className="flex size-9 shrink-0 items-center justify-center rounded-full border border-primary/40 bg-primary/10 text-primary">
            <UserRound className="size-5" aria-hidden="true" />
          </div>
          <span className="hidden max-w-40 truncate text-sm font-medium sm:block" title={name}>{name}</span>
          <span className="sr-only sm:hidden">{name}</span>
        </Link>
        <Button size="icon-lg" variant="ghost" onClick={onSignOut} disabled={signingOut} aria-label={t(signingOut ? 'header.signingOut' : 'header.signOut')} title={t('header.signOut')}><LogOut /></Button>
      </div>
    </header>
  )
}
