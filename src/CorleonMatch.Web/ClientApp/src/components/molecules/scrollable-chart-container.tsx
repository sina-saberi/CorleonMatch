import { useEffect, useRef, useState, type ComponentProps } from 'react'
import { useTranslation } from 'react-i18next'
import { ChartContainer } from '@/components/ui/chart'
import { cn } from '@/lib/utils'

type Props = ComponentProps<typeof ChartContainer> & {
  categoryCount: number
  seriesCount?: number
}

export function ScrollableChartContainer({ categoryCount, seriesCount = 1, className, ...props }: Props) {
  const { t } = useTranslation()
  const viewport = useRef<HTMLDivElement>(null)
  const canvas = useRef<HTMLDivElement>(null)
  const [overflowing, setOverflowing] = useState(false)
  const width = Math.max(0, categoryCount) * Math.max(88, seriesCount * 24 + 40) + 72

  useEffect(() => {
    const region = viewport.current
    const chart = canvas.current
    if (!region || !chart) return
    const observer = new ResizeObserver(() => setOverflowing(chart.getBoundingClientRect().width > region.clientWidth + 1))
    observer.observe(region)
    observer.observe(chart)
    return () => observer.disconnect()
  }, [])

  return <div className="min-w-0">
    <div ref={viewport} dir="ltr" role={overflowing ? 'region' : undefined}
      aria-label={overflowing ? t('chartScroll.region') : undefined} tabIndex={overflowing ? 0 : undefined}
      className="max-w-full overflow-x-auto overscroll-x-contain rounded-md [scrollbar-color:var(--border)_var(--card)] [scrollbar-width:thin] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary">
      <div ref={canvas} className="grid w-max min-w-full sm:w-full">
        {/* Intrinsic SVG width sizes the mobile canvas without inline styles. */}
        <svg aria-hidden="true" focusable="false" width={width} height={1} className="pointer-events-none col-start-1 row-start-1 max-w-none sm:hidden" />
        <ChartContainer {...props} className={cn('col-start-1 row-start-1 min-w-0', className)} />
      </div>
    </div>
    {overflowing && <p className="mt-2 text-start text-xs text-muted-foreground">{t('chartScroll.hint')}</p>}
  </div>
}
