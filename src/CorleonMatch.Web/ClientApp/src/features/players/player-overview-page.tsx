import { ContentState } from '@/components/organisms/content-state'
import { useTranslation } from 'react-i18next'
import { Trophy, Award, Crosshair, Flame, Shield } from 'lucide-react'
import { LineChart, Line, CartesianGrid, XAxis, YAxis } from 'recharts'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { ChartContainer, ChartTooltip, type ChartConfig } from '@/components/ui/chart'
import { ChartTooltipContent } from '@/components/molecules/chart-tooltip-content'
import { formatNumber } from '@/lib/number-format'
import { formatDateTime } from '@/lib/date-time'
import { resolveLanguage } from '@/localization/i18n'
import { mapCatalog } from '@/constants/game-catalog'
import { usePlayerProfile } from './player-profile-context'

export function PlayerOverviewPage() {
    const { career, matches, reportsAvailable, reportsError } = usePlayerProfile()
    const { t, i18n } = useTranslation()
    const language = resolveLanguage(i18n.resolvedLanguage)
    const n = (value: number | null | undefined, digits = 0, percent = false) => value == null ? '—' : formatNumber(value, language, percent ? { style: 'percent', maximumFractionDigits: 1 } : { minimumFractionDigits: digits, maximumFractionDigits: digits })
    const attributes = [
        { label: 'accuracy', value: n(career?.accuracy, 0, true) },
        { label: 'killsPerRound', value: n(career?.killsPerRound, 2) },
        { label: 'adr', value: n(career?.adr, 1) },
        { label: 'assistsPerRound', value: n(career?.assistsPerRound, 2) },
        { label: 'survivalRate', value: n(career?.survival, 0, true) },
        { label: 'clutchRate', value: n(career?.clutchRate, 0, true) },
    ] as const
    const achievements = [
        { key: 'cups', icon: Trophy, value: n(career?.cups) },
        { key: 'mvps', icon: Award, value: n(career?.mvps) },
        { key: 'bestKills', icon: Crosshair, value: n(career?.bestKills) },
        { key: 'streak', icon: Flame, value: n(career?.streak) },
        { key: 'clutchRate', icon: Shield, value: n(career?.clutchRate, 0, true) },
    ] as const
    const history = matches.map((match, index) => ({
        match: n(index + 1), map: mapCatalog.find(m => m.id === match.map)?.name ?? match.map,
        date: formatDateTime(match.date, language, 'shortDate'), value: match.players[0].rating
    }))
    const config = { value: { label: t('profile.mapRating'), color: 'var(--primary)' } } satisfies ChartConfig
    return (
        <div className="grid min-w-0 gap-3 lg:grid-cols-2">
            <Card className="min-w-0 border ring-0">
                <CardHeader>
                    <CardTitle>{t('profile.attributes')}</CardTitle>
                </CardHeader>
                <CardContent className="grid grid-cols-2 gap-3">{attributes.map(({ label, value }) => <div key={label} className="rounded-lg border bg-background/30 p-3"><p className="text-xs text-muted-foreground">{t(`profile.${label}`)}</p><strong className="text-xl tabular-nums text-primary">{value}</strong></div>)}</CardContent></Card>
            <Card className="border ring-0">
                <CardHeader>
                    <CardTitle>
                        {t('profile.achievements')}
                    </CardTitle>
                </CardHeader>
                <CardContent className="flex flex-col divide-y">
                    {achievements.map(({ key, icon: Icon, value }) =>
                        <div key={key} className="flex items-center gap-3 py-3">
                            <Icon className="size-5 text-primary" />
                            <span className="flex-1 text-sm">{t(`profile.${key}`)}</span>
                            <strong className="tabular-nums">{value}</strong>
                        </div>
                    )}
                </CardContent>
            </Card>
            <Card className="min-w-0 border ring-0 lg:col-span-2"><CardHeader><CardTitle>{t('profile.progression')}</CardTitle></CardHeader><CardContent>{history.some(point => point.value != null) ? <ChartContainer config={config} className="h-56 w-full aspect-auto" dir="ltr"><LineChart data={history} accessibilityLayer><CartesianGrid vertical={false} strokeDasharray="3 3" /><XAxis dataKey="match" axisLine={false} tickLine={false} /><YAxis width="auto" axisLine={false} tickLine={false} tickFormatter={v => n(Number(v), 2)} /><ChartTooltip content={<ChartTooltipContent labelFormatter={(_, payload) => [payload[0]?.payload.map, payload[0]?.payload.date].filter(Boolean).join(' · ')} formatter={v => [n(Number(v), 2), t('profile.mapRating')]} />} /><Line dataKey="value" stroke="var(--primary)" strokeWidth={2} dot={{ r: 3 }} connectNulls={false} /></LineChart></ChartContainer> : <ContentState mode={reportsError ? 'error' : !reportsAvailable ? 'loading' : matches.length ? 'error' : 'empty'} message={t(reportsError ? 'common.connectionError' : !reportsAvailable ? 'common.loading' : matches.length ? 'dashboard.dataUnavailable' : 'profile.noMatches')} />}</CardContent></Card>
        </div>
    )
}
