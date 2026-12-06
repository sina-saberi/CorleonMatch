import type { ReactNode } from 'react'
import { AppHeader } from '@/components/organisms/app-header'
import { AppSidebar } from '@/components/organisms/app-sidebar'
import { MobileNavigation } from '@/components/organisms/mobile-navigation'
import { Alert, AlertDescription } from '@/components/ui/alert'

type AppLayoutProps = {
  children: ReactNode
  name: string
  signingOut: boolean
  signOutError: string
  onSignOut: () => void
}

export function AppLayout({ children, name, signingOut, signOutError, onSignOut }: AppLayoutProps) {
  return (
    <div className="dark flex h-dvh overflow-hidden bg-background text-foreground">
      <AppSidebar />
      <div className="flex min-w-0 flex-1 flex-col">
        <AppHeader name={name} signingOut={signingOut} onSignOut={onSignOut} />
        <main className="min-h-0 min-w-0 flex-1 overflow-y-auto overscroll-contain p-3 sm:p-5">
          {signOutError && <Alert variant="destructive" className="mb-4"><AlertDescription>{signOutError}</AlertDescription></Alert>}
          {children}
        </main>
        <MobileNavigation />
      </div>
    </div>
  )
}
