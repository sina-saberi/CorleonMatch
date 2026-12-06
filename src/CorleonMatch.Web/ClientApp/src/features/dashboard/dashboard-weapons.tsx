import { Star } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { weaponAssets } from '@/constants/assets'
import { Progress } from '@/components/ui/progress'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

const weapons = [
  { name: 'AK-47', image: weaponAssets.ak47, share: 28 },
  { name: 'M4A1', image: weaponAssets.m4a1, share: 22 },
  { name: 'AWP', image: weaponAssets.awp, share: 14 },
  { name: 'Desert Eagle', image: weaponAssets.deagle, share: 13 },
  { name: 'USP', image: weaponAssets.usp, share: 8 },
]

export function DashboardWeapons() {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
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
                <span className="tabular-nums text-muted-foreground">{formatNumber(weapon.share / 100, language, { style: 'percent' })}</span>
              </div>
              <Progress value={weapon.share} dir="ltr" aria-label={weapon.name} className="rtl:-scale-x-100" />
            </div>
          </div>
        ))}
      </CardContent>
    </Card>
  )
}