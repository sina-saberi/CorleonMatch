import { useState } from 'react'
import { Bell, CalendarDays, LogOut, Mail, UserRound } from 'lucide-react'
import { assets } from '@/constants/assets'
import { Button } from '@/components/ui/button'

type AppHeaderProps = {
  name: string
  signingOut: boolean
  onSignOut: () => void
}

export function AppHeader({ name, signingOut, onSignOut }: AppHeaderProps) {
  const [date] = useState(() => new Intl.DateTimeFormat(undefined, { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' }).format(new Date()))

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
        <Button size="icon-lg" variant="ghost" disabled aria-label="Notifications (coming soon)"><Bell /></Button>
        <Button size="icon-lg" variant="ghost" className="hidden sm:inline-flex" disabled aria-label="Messages (coming soon)"><Mail /></Button>
        <div className="flex min-w-0 items-center gap-2 border-s ps-3">
          <div className="flex size-9 shrink-0 items-center justify-center rounded-full border border-primary/40 bg-primary/10 text-primary">
            <UserRound className="size-5" aria-hidden="true" />
          </div>
          <span className="hidden max-w-40 truncate text-sm font-medium sm:block" title={name}>{name}</span>
          <span className="sr-only sm:hidden">{name}</span>
        </div>
        <Button size="icon-lg" variant="ghost" onClick={onSignOut} disabled={signingOut} aria-label="Sign out" title="Sign out"><LogOut /></Button>
      </div>
    </header>
  )
}
