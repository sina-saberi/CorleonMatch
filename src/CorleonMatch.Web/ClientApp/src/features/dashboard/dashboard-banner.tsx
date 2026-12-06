import { useTranslation } from 'react-i18next'
import { assets } from '@/constants/assets'

export function DashboardBanner() {
  const { t } = useTranslation()

  return (
    <section aria-label={t('navigation.dashboard')}
      className="relative isolate h-44 overflow-hidden rounded-xl border bg-card sm:h-40">
      <div aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 -z-10 w-full overflow-hidden sm:w-[90%] sm:max-w-[960px]">
        <img src={assets.dashboardBanner} alt="" fetchPriority="high"
          className="absolute top-0 left-0 h-full w-full object-cover object-left-top" />
        <div className="absolute inset-y-0 right-0 hidden w-1/3 bg-linear-to-l from-card to-transparent sm:block" />
      </div>
      <div aria-hidden="true"
        className="absolute inset-0 -z-10 bg-linear-to-t from-background/95 via-background/35 to-transparent sm:bg-linear-to-l sm:from-background/90 sm:via-background/35 sm:to-transparent" />
      <div className="absolute right-4 bottom-4 left-4 flex flex-col items-end gap-1 text-right sm:right-6 sm:bottom-auto sm:left-auto sm:top-1/2 sm:-translate-y-1/2 lg:right-8">
        <h1 dir="ltr" className="font-sans text-xl font-black italic tracking-tight text-foreground sm:text-3xl xl:text-4xl">
          CORLEON <span className="text-primary">MATCH</span>
        </h1>
        <p className="text-xs font-medium text-foreground sm:text-sm">{t('dashboard.bannerDescription')}</p>
        <p dir="ltr" className="font-sans text-xs text-muted-foreground sm:text-sm">Counter-Strike: Source</p>
      </div>
    </section>
  )
}