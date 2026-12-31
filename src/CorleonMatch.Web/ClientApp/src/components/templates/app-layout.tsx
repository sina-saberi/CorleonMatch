import { useState, type ReactNode } from 'react'
import { useLocation } from 'react-router-dom'
import { MobilePageActionsContext } from './mobile-page-actions-context'
import { AppHeader } from '@/components/organisms/app-header'
import { AppSidebar } from '@/components/organisms/app-sidebar'
import { MobileNavigation } from '@/components/organisms/mobile-navigation'
import { Alert, AlertDescription } from '@/components/ui/alert'

type AppLayoutProps = {
  children: ReactNode
  name: string
  avatarUrl?: string
  signingOut: boolean
  signOutError: string
  onSignOut: () => void
  pulseAction?: ReactNode
}

export function AppLayout({ children, name, avatarUrl, signingOut, signOutError, onSignOut, pulseAction }: AppLayoutProps) {
  const { pathname } = useLocation()
  const isReports = pathname === '/reports' || pathname.startsWith('/reports/')
  const [mobileActions, setMobileActions] = useState<HTMLDivElement | null>(null)
  return (
    <MobilePageActionsContext.Provider value={mobileActions}>
    <div className="dark scheme-dark [scrollbar-color:var(--border)_var(--background)] [scrollbar-width:thin] fixed inset-0 flex overflow-hidden bg-background text-foreground">
      <AppSidebar />
      <div className="flex min-h-0 min-w-0 flex-1 flex-col overflow-hidden">
        <AppHeader name={name} avatarUrl={avatarUrl} signingOut={signingOut} onSignOut={onSignOut} pulseAction={pulseAction} />
        <main className={`min-h-0 min-w-0 flex-1 overflow-x-hidden overflow-y-auto [scrollbar-width:thin] overscroll-contain ${isReports ? "p-0" : "p-3 sm:p-5"}`}>
          {signOutError && <Alert variant="destructive" className="mb-4"><AlertDescription>{signOutError}</AlertDescription></Alert>}
          {children}
        </main>
        <div ref={setMobileActions} className="shrink-0 bg-card lg:hidden" />
        <MobileNavigation />
      </div>
    </div>
    </MobilePageActionsContext.Provider>
  )
}
