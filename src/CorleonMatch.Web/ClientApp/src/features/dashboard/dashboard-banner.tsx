import { useTranslation } from 'react-i18next'
import { assets } from '@/constants/assets'

export function DashboardBanner() {
  const { t, i18n } = useTranslation()

  return (
    <section
      aria-label={t('navigation.dashboard')}
      className="relative isolate h-40 overflow-hidden rounded-xl border bg-card"
    >
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
        <img
          src={assets.dashboardBannerBackground}
          alt=""
          fetchPriority="high"
          className="absolute inset-0 size-full object-cover object-center"
        />
        <img
          src={assets.dashboardBannerSoldiers}
          alt=""
          className="absolute bottom-0 left-0 h-full w-auto max-w-none"
        />
        <img
          src={assets.dashboardBannerEffect}
          alt=""
          className="absolute top-0 right-0 hidden h-full w-auto max-w-none sm:block"
        />
        <div className="absolute inset-0 bg-linear-to-t from-background/90 via-transparent to-transparent sm:bg-linear-to-l sm:from-background/40 sm:via-transparent sm:to-transparent" />
      </div>
      <div dir={i18n.dir()} className="absolute right-4 bottom-4 left-4 flex flex-col items-end gap-1 text-right rtl:items-start sm:right-6 sm:bottom-auto sm:left-auto sm:top-1/2 sm:-translate-y-1/2 lg:right-8">
        <h1 dir="ltr" className="font-sans text-xl font-black italic tracking-tight text-foreground sm:text-3xl xl:text-4xl">
          CORLEON <span className="text-primary">MATCH</span>
        </h1>
        <p className="text-xs font-medium text-foreground sm:text-sm">{t('dashboard.bannerDescription')}</p>
        <p dir="ltr" className="font-sans text-xs text-muted-foreground sm:text-sm">Counter-Strike: Source</p>
      </div>
    </section>
  )
}
