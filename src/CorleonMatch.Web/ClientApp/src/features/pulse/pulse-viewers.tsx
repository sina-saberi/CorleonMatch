import { useState } from 'react'
import { ChevronLeft, ChevronRight, Users } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useGetPulseViewers } from '@/api/generated/pulse-engagement/pulse-engagement'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { ContentState } from '@/components/organisms/content-state'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'

const pageSize = 10

export function PulseViewers({ pulseId }: { pulseId: string }) {
  const { t, i18n } = useTranslation()
  const language = resolveLanguage(i18n.resolvedLanguage)
  const [page, setPage] = useState(0)
  const query = useGetPulseViewers(pulseId, { page, pageSize }, { query: { refetchInterval: 30_000 } })
  const total = Number(query.data?.total ?? 0)
  const current = Number(query.data?.page ?? 0)
  const pages = Math.max(1, Math.ceil(total / pageSize))
  const n = (value: number) => formatNumber(value, language)

  return <Card className="min-w-0 border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><Users className="size-5 text-primary" />{t('pulse.viewerList')}</CardTitle></CardHeader>
    <CardContent className="grid gap-3">
      {query.isPending ? <ContentState mode="loading" /> : query.isError ? <ContentState mode="error" onRetry={() => void query.refetch()} /> : query.data?.items.length ? <div className="overflow-x-auto">
        <table className="w-full text-sm">
          <caption className="sr-only">{t('pulse.viewerList')}</caption>
          <thead><tr className="border-b text-muted-foreground"><th scope="col" className="p-2 text-start font-medium">{t('pulse.viewerName')}</th><th scope="col" className="p-2 text-end font-medium whitespace-nowrap">{t('pulse.firstRead')}</th></tr></thead>
          <tbody>{query.data.items.map(viewer => <tr key={viewer.userId} className="border-b last:border-0">
            <td className="p-2"><span className="flex items-center gap-2"><PlayerAvatar name={viewer.name} /><bdi className="wrap-break-word">{viewer.name}</bdi></span></td>
            <td className="p-2 text-end whitespace-nowrap tabular-nums">{formatDateTime(`${viewer.readDate}T${viewer.readTime}Z`, language, 'dateTime')}</td>
          </tr>)}</tbody>
        </table>
      </div> : <ContentState message={t('pulse.noViewers')} />}
      {!query.isError && !query.isPending && <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-3">
        <span className="text-xs text-muted-foreground">{t('pulse.viewerCount', { countText: n(total) })}</span>
        <div className="flex items-center gap-2">
          <Button type="button" variant="outline" size="icon-sm" disabled={!current || query.isFetching} aria-label={t('pulse.previous')} onClick={() => setPage(current - 1)}><ChevronLeft className="rtl:rotate-180" /></Button>
          <span className="text-xs tabular-nums">{n(current + 1)} / {n(pages)}</span>
          <Button type="button" variant="outline" size="icon-sm" disabled={current + 1 >= pages || query.isFetching} aria-label={t('pulse.next')} onClick={() => setPage(current + 1)}><ChevronRight className="rtl:rotate-180" /></Button>
        </div>
      </div>}
    </CardContent>
  </Card>
}
