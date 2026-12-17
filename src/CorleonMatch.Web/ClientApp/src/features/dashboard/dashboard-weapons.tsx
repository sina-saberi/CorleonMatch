// TODO(BACKEND_REPORT): Weapon breakdown metrics have no persisted backend coverage; this panel remains empty until real report data is bound.
import { Star } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { weaponAssets } from '@/constants/assets'
import { Progress } from '@/components/ui/progress'

const weapons = [
  { name: 'AK-47', image: weaponAssets.ak47, share: null },
  { name: 'M4A1', image: weaponAssets.m4a1, share: null },
  { name: 'AWP', image: weaponAssets.awp, share: null },
  { name: 'Desert Eagle', image: weaponAssets.deagle, share: null },
  { name: 'USP', image: weaponAssets.usp, share: null },
]

export function DashboardWeapons() {
  const { t } = useTranslation()
  return (
    <Card size="sm" className="min-w-0 border ring-0">
      <CardHeader>
        <CardTitle className="flex items-center justify-between gap-2">
          {t('dashboard.favoriteWeapons')}<Star className="size-4 shrink-0 text-primary" />
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col justify-between gap-3">
        {weapons.map(weapon => (
          <div key={weapon.name} className="flex min-h-8 flex-1 items-center gap-3">
            <img src={weapon.image} alt="" className="h-8 w-20 shrink-0 object-contain brightness-0 invert" />
            <div className="flex min-w-0 flex-1 flex-col gap-1.5">
              <div className="flex items-center justify-between gap-2 text-xs">
                <span dir="ltr" className="font-medium">{weapon.name}</span>
                <span className="tabular-nums text-muted-foreground">—</span>
              </div>
              <Progress value={weapon.share ?? 0} dir="ltr" aria-label={weapon.name} className="rtl:-scale-x-100" />
            </div>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}