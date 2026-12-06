import { ArrowLeft, Trophy } from 'lucide-react'
import { Link, Navigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useSession } from '@/features/auth/auth-queries'
import { Button } from '@/components/ui/button'
import { Card } from '@/components/ui/card'

export function TournamentCreatePage() {
  const { t } = useTranslation()
  const { user } = useSession()
  if (!user?.roles.includes('Administrator')) return <Navigate to="/tournaments" replace />
  return (
    <div className="flex flex-col gap-4">
      <Button asChild variant="ghost" className="w-fit"><Link to="/tournaments"><ArrowLeft className="rtl:rotate-180" />{t('tournaments.back')}</Link></Button>
      <Card className="items-center gap-3 border p-8 text-center ring-0">
        <Trophy className="size-10 text-primary" />
        <h1 className="text-xl font-semibold">{t('tournaments.create')}</h1>
        <p className="max-w-md text-sm text-muted-foreground">{t('tournaments.creationPending')}</p>
      </Card>
    </div>
  )
}
