import type { ComponentProps } from 'react'
import { useTranslation } from 'react-i18next'
import { ChartTooltipContent as BaseChartTooltipContent } from '@/components/ui/chart'

export function ChartTooltipContent(props: ComponentProps<typeof BaseChartTooltipContent>) {
  const { i18n } = useTranslation()
  return <div dir={i18n.dir()} className="text-start"><BaseChartTooltipContent {...props} /></div>
}
