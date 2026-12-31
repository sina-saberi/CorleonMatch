import { Activity, ArrowLeft } from 'lucide-react'
import { Link, useLocation, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { PageHeader } from '@/components/organisms/page-header'
import { ContentState } from '@/components/organisms/content-state'
import { Card, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { formatDateTime } from '@/lib/date-time'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { usePulseDetail } from './pulse-queries'
import { PulseActions } from './pulse-actions'
import { PulseStatusBadge, PulseChannels } from './pulse-indicators'
import { PulsePollPreview } from './pulse-poll-preview'
import { PulseSummaryView } from './pulse-summary-view'
import { summaryText } from './pulse-summary'
import { PulseViewers } from './pulse-viewers'

export function PulseDetailsPage() {
  const { id } = useParams()
  const { search } = useLocation()
  const { t, i18n } = useTranslation()
  const query = usePulseDetail(id ?? '')
  const item = query.data
  const language = resolveLanguage(i18n.resolvedLanguage)
  const back = <Button asChild variant="outline" size="sm"><Link to={`/pulse${search}`}><ArrowLeft className="rtl:rotate-180" />{t('pulse.back')}</Link></Button>
  if (query.isPending) return <ContentState mode="loading" />
  if (query.isError) return <ContentState mode="error" onRetry={() => void query.refetch()} action={back} />
  if (!item) return <ContentState message={t('pulse.notFound')} action={back} />
  const metric = item.type === 'poll' ? item.votes : item.views
  return <div className="flex min-w-0 flex-col gap-5">
    <div>{back}</div>
    <PageHeader title={t('pulse.details')} icon={Activity} action={<PulseActions item={item} showDetails={false} />} />
    <div className="grid items-start gap-4 lg:grid-cols-3">
      <Card className="border ring-0 lg:col-span-2"><CardContent className="flex flex-col gap-5">
        <div className="flex items-center gap-3"><PulseStatusBadge status={item.status} /><span className="text-xs text-muted-foreground">{t(`pulse.${item.type}`)}</span></div>
        <h2 className="text-2xl font-semibold wrap-break-word"><bdi>{item.title}</bdi></h2>
        {summaryText(item.summary).trim() ? <PulseSummaryView value={item.summary} /> : <p className="text-sm text-muted-foreground">{t('pulse.noSummary')}</p>}
        {item.type === 'poll' && <PulsePollPreview key={item.id} answers={item.answers} disabled showResults />}
      </CardContent></Card>
      <Card className="border ring-0"><CardContent className="flex flex-col gap-5">
        <h2 className="font-semibold">{t('pulse.overview')}</h2>
        <dl className="grid gap-5 text-sm">
          <div className="flex items-center justify-between gap-3"><dt className="text-muted-foreground">{t('pulse.channels')}</dt><dd><PulseChannels item={item} /></dd></div>
          <div><dt className="text-xs text-muted-foreground">{t('pulse.date')}</dt><dd className="mt-1 tabular-nums">{formatDateTime(`${item.date}T${item.time}Z`, language, 'dateTime')}</dd></div>
          <div><dt className="text-xs text-muted-foreground">{t(item.type === 'poll' ? 'pulse.participants' : 'pulse.viewers')}</dt><dd className="mt-1 text-2xl font-bold tabular-nums">{metric === null ? '—' : formatNumber(Number(metric), language)}</dd></div>
          <div><dt className="text-xs text-muted-foreground">{t('pulse.telegramDelivery')}</dt><dd className="mt-1">{t(item.telegramStatus === 'sent' ? 'pulse.deliverySent' : item.telegramStatus === 'failed' ? 'pulse.deliveryFailed' : item.telegramStatus === 'uncertain' ? 'pulse.deliveryUncertain' : item.telegramStatus === 'expired' ? 'pulse.deliveryExpired' : item.telegramStatus === 'disabled' ? 'pulse.deliveryDisabled' : 'pulse.deliveryQueued')}</dd></div>
          {item.type === 'poll' && <><div><dt>{t('pulse.website')}</dt><dd>{formatNumber(Number(item.websiteVotes), language)}</dd></div><div><dt>{t('pulse.telegram')}</dt><dd>{formatNumber(Number(item.telegramVotes), language)}</dd></div></>}
        </dl>
      </CardContent></Card>
    </div>
    <PulseViewers key={item.id} pulseId={item.id} />
  </div>
}
