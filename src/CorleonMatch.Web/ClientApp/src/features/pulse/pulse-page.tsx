import { columnPinClassName } from '@/lib/table-column-pinning'
import { useState } from 'react'
import { Activity, Archive, ArrowDownUp, Check, ChevronLeft, ChevronRight, Clock3, FileText, ListFilter, Megaphone, Plus, Search, Send, Vote, Zap } from 'lucide-react'
import { Link, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { ContentState } from '@/components/organisms/content-state'
import { Card, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { useSession } from '@/features/auth/auth-queries'
import { PulseActions } from './pulse-actions'
import { PulseDraftDialog } from './pulse-draft-dialog'
import { PulseChannels, PulseStatusBadge } from './pulse-indicators'
import { usePulsePreviewStore, type PulseType } from './pulse-preview-store'
import { summaryText } from './pulse-summary'

const statuses = ['draft', 'scheduled', 'live', 'closed', 'archived'] as const
const types = ['all', 'announcement', 'poll'] as const
const pageSize = 8

export function PulsePage() {
  const { t, i18n } = useTranslation()
  const { user } = useSession()
  const items = usePulsePreviewStore(state => state.items)
  const [params, setParams] = useSearchParams()
  const [creating, setCreating] = useState<PulseType | null>(null)
  const [chooserOpen, setChooserOpen] = useState(false)
  const [quickActionsOpen, setQuickActionsOpen] = useState(false)
  const [sortOpen, setSortOpen] = useState(false)
  const search = params.get('search') ?? ''
  const type = params.get('type') ?? 'all'
  const status = params.get('status') ?? 'all'
  const oldest = params.get('sort') === 'oldest'
  const language = resolveLanguage(i18n.resolvedLanguage)
  const n = (value: number) => formatNumber(value, language)
  const update = (key: string, value: string) => setParams(previous => {
    const next = new URLSearchParams(previous)
    if (value && value !== 'all') next.set(key, value); else next.delete(key)
    if (key !== 'page') next.delete('page')
    return next
  }, { replace: true })
  const filtered = items.filter(item => (type === 'all' || item.type === type) && (status === 'all' || item.status === status) && `${item.title} ${summaryText(item.summary)}`.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()))
    .sort((a, b) => `${a.date}T${a.time}`.localeCompare(`${b.date}T${b.time}`) * (oldest ? 1 : -1))
  const pages = Math.max(1, Math.ceil(filtered.length / pageSize))
  const requestedPage = Number(params.get('page') ?? 0)
  const page = Math.max(0, Math.min(Number.isFinite(requestedPage) ? Math.floor(requestedPage) : 0, pages - 1))
  const stats = [
    { key: 'total', value: items.length, icon: FileText, filter: 'all' },
    { key: 'live', value: items.filter(item => item.status === 'live').length, icon: Activity, filter: 'live' },
    { key: 'drafts', value: items.filter(item => item.status === 'draft').length, icon: Archive, filter: 'draft' },
    { key: 'scheduled', value: items.filter(item => item.status === 'scheduled').length, icon: Clock3, filter: 'scheduled' },
  ] as const
  const create = (value: PulseType) => { setChooserOpen(false); setQuickActionsOpen(false); setCreating(value) }

  return <div className="flex min-w-0 flex-col gap-4">
    <h1 className="sr-only">{t('pulse.title')}</h1>
    <section aria-label={t('pulse.overview')} className="grid grid-cols-2 gap-3 xl:grid-cols-4">
      {stats.map(({ key, value, icon: Icon, filter }) => <Card key={key} className="border ring-0"><CardContent>
        <button type="button" onClick={() => update('status', filter)} className="flex w-full items-center justify-between gap-3 rounded-md text-start outline-none focus-visible:ring-2 focus-visible:ring-ring">
          <div><p className="text-xs text-muted-foreground">{t(`pulse.${key}`)}</p><p className="mt-2 text-2xl font-bold tabular-nums">{n(value)}</p></div>
          <span className="rounded-lg border border-primary/20 bg-primary/5 p-2 text-primary"><Icon className="size-5" aria-hidden="true" /></span>
        </button>
      </CardContent></Card>)}
    </section>

    <div className="flex w-full min-w-0 items-center gap-2 rounded-xl border bg-card p-3">
      <div className="grid size-9 shrink-0 place-items-center rounded-lg border border-primary/25 bg-primary/10 text-primary" aria-hidden="true"><Activity className="size-5" /></div>
      <div className="relative min-w-0 flex-1 sm:max-w-sm"><Search className="pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" aria-hidden="true" /><Input type="search" value={search} onChange={event => update('search', event.target.value)} placeholder={t('pulse.search')} aria-label={t('pulse.search')} className="ps-9" /></div>
      <Popover>
        <PopoverTrigger asChild><Button variant={type !== 'all' || status !== 'all' ? 'secondary' : 'outline'} size="icon" className="shrink-0" aria-label={t('pulse.filters')} title={t('pulse.filters')}><ListFilter className="size-4" /></Button></PopoverTrigger>
        <PopoverContent align="start" className="w-56 p-1">
          <div role="group" aria-label={t('pulse.contentType')}>
            <p className="px-3 py-2 text-xs font-medium text-muted-foreground">{t('pulse.contentType')}</p>
            {types.map(value => <Button key={value} variant="ghost" className="w-full justify-start" aria-pressed={type === value} onClick={() => update('type', value)}>{t(value === 'all' ? 'pulse.allContent' : value === 'poll' ? 'pulse.polls' : 'pulse.announcements')}{type === value && <Check className="ms-auto size-4" />}</Button>)}
          </div>
          <div role="group" aria-label={t('pulse.status')} className="mt-1 border-t pt-1">
            <p className="px-3 py-2 text-xs font-medium text-muted-foreground">{t('pulse.status')}</p>
            {(['all', ...statuses] as const).map(value => <Button key={value} variant="ghost" className="w-full justify-start" aria-pressed={status === value} onClick={() => update('status', value)}>{t(value === 'all' ? 'pulse.allStatuses' : `pulse.${value}`)}{status === value && <Check className="ms-auto size-4" />}</Button>)}
          </div>
        </PopoverContent>
      </Popover>
      <Popover open={sortOpen} onOpenChange={setSortOpen}>
        <PopoverTrigger asChild><Button variant="outline" size="icon" className="shrink-0" aria-label={t('pulse.sorting')} title={t('pulse.sorting')}><ArrowDownUp className="size-4" /></Button></PopoverTrigger>
        <PopoverContent align="start" className="w-56 p-1">
          <div role="group" aria-label={t('pulse.sorting')}>
            <Button variant="ghost" className="w-full justify-start" aria-pressed={!oldest} onClick={() => { update('sort', ''); setSortOpen(false) }}>{t('pulse.newest')}{!oldest && <Check className="ms-auto size-4" />}</Button>
            <Button variant="ghost" className="w-full justify-start" aria-pressed={oldest} onClick={() => { update('sort', 'oldest'); setSortOpen(false) }}>{t('pulse.oldest')}{oldest && <Check className="ms-auto size-4" />}</Button>
          </div>
        </PopoverContent>
      </Popover>
      <Popover open={quickActionsOpen} onOpenChange={setQuickActionsOpen}>
        <PopoverTrigger asChild><Button variant="outline" size="icon" className="shrink-0" aria-label={t('pulse.quickActions')} title={t('pulse.quickActions')}><Zap className="size-4" /></Button></PopoverTrigger>
        <PopoverContent align="start" className="w-56 p-1">
          <Button variant="ghost" className="w-full justify-start" onClick={() => create('announcement')}><Megaphone />{t('pulse.newAnnouncement')}</Button>
          <Button variant="ghost" className="w-full justify-start" onClick={() => create('poll')}><Vote />{t('pulse.newPoll')}</Button>
          <Button variant="ghost" className="w-full justify-start" onClick={() => { update('status', 'draft'); setQuickActionsOpen(false) }}><FileText />{t('pulse.viewDrafts')}</Button>
          {user?.grantedPermissions?.includes('telegram.manage') && <Button asChild variant="ghost" className="w-full justify-start" onClick={() => setQuickActionsOpen(false)}><Link to="/settings/telegram"><Send />{t('pulse.telegramSettings')}</Link></Button>}
        </PopoverContent>
      </Popover>
      <Popover open={chooserOpen} onOpenChange={setChooserOpen}><PopoverTrigger asChild><Button size="icon" className="ms-auto shrink-0" aria-label={t('pulse.create')} title={t('pulse.create')}><Plus /></Button></PopoverTrigger><PopoverContent align="end" className="w-56 p-1">
        <Button variant="ghost" className="w-full justify-start" onClick={() => create('announcement')}><Megaphone />{t('pulse.newAnnouncement')}</Button>
        <Button variant="ghost" className="w-full justify-start" onClick={() => create('poll')}><Vote />{t('pulse.newPoll')}</Button>
      </PopoverContent></Popover>
    </div>

    <Card className="min-w-0 border ring-0"><CardContent className="flex flex-col gap-3">
      <div className="overflow-x-auto [scrollbar-width:thin]">
        <table className="w-full min-w-[760px] text-sm">
          <caption className="sr-only">{t('pulse.allContent')}</caption>
          <thead><tr className="border-b text-muted-foreground">{(['contentTitle', 'contentType', 'status', 'channels', 'date', 'engagement'] as const).map(key => <th key={key} scope="col" className={key === 'contentTitle' ? 'p-2 text-start font-medium whitespace-nowrap' : 'p-2 text-center font-medium whitespace-nowrap'}>{t(`pulse.${key}`)}</th>)}<th scope="col" className={columnPinClassName('end', 'w-24 min-w-24 px-4 text-end whitespace-nowrap', true)}>{t('pulse.actions')}</th></tr></thead>
          <tbody>{filtered.slice(page * pageSize, (page + 1) * pageSize).map(item => <tr key={item.id} className="border-b last:border-0">
            <td className="p-2"><div className="w-64 xl:w-80"><Link to={{ pathname: `/pulse/${item.id}`, search: params.toString() }} title={item.title} className="block truncate rounded-sm font-medium outline-none hover:text-primary focus-visible:ring-2 focus-visible:ring-ring"><bdi>{item.title}</bdi></Link><p title={summaryText(item.summary)} className="min-h-4 truncate text-xs leading-4 text-muted-foreground"><bdi>{summaryText(item.summary)}</bdi></p></div></td>
            <td className="px-3 text-center whitespace-nowrap"><span className="inline-flex items-center gap-2 whitespace-nowrap">{item.type === 'poll' ? <Vote className="size-4 shrink-0" /> : <Megaphone className="size-4 shrink-0" />}{t(`pulse.${item.type}`)}</span></td>
            <td className="px-3 text-center whitespace-nowrap"><PulseStatusBadge status={item.status} /></td>
            <td className="px-3 text-center"><PulseChannels item={item} /></td>
            <td className="px-3 whitespace-nowrap text-center tabular-nums">{formatDateTime(`${item.date}T${item.time}Z`, language, 'dateTime')}</td>
            <td className="px-3 text-center whitespace-nowrap tabular-nums">{item.type === 'poll' ? item.votes === null ? '—' : t('pulse.voteCount', { countText: n(item.votes) }) : item.views === null ? '—' : t('pulse.viewCount', { countText: n(item.views) })}</td>
            <td className={columnPinClassName('end', 'w-24 min-w-24 px-4 text-end')}><PulseActions item={item} /></td>
          </tr>)}</tbody>
        </table>
      </div>
      {!filtered.length && <ContentState message={t(items.length ? 'pulse.noResults' : 'pulse.empty')} action={items.length ? <Button variant="outline" onClick={() => setParams({})}>{t('pulse.clearFilters')}</Button> : <Button onClick={() => create('announcement')}><Plus />{t('pulse.newAnnouncement')}</Button>} />}
      <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3"><p role="status" className="text-xs text-muted-foreground">{t('pulse.contentCount', { countText: n(filtered.length) })}</p><div className="flex items-center gap-2">
        <Button variant="outline" size="icon-sm" disabled={page === 0} aria-label={t('pulse.previous')} onClick={() => update('page', String(page - 1))}><ChevronLeft className="rtl:rotate-180" /></Button>
        <span className="text-xs tabular-nums">{n(page + 1)} / {n(pages)}</span>
        <Button variant="outline" size="icon-sm" disabled={page + 1 >= pages} aria-label={t('pulse.next')} onClick={() => update('page', String(page + 1))}><ChevronRight className="rtl:rotate-180" /></Button>
      </div></div>
    </CardContent></Card>
    {creating && <PulseDraftDialog type={creating} onClose={() => setCreating(null)} />}
  </div>
}
