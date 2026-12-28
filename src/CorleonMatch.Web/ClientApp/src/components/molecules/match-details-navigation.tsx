import type { ReactElement, ReactNode } from 'react'
import { Trophy, ChartNoAxesColumn, Settings2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'

const sections = [{ id: 'overview', icon: Trophy }, { id: 'statistics', icon: ChartNoAxesColumn }, { id: 'configuration', icon: Settings2 }] as const
export type MatchDetailSection = typeof sections[number]['id']

type Props = {
  label?: string
  active?: MatchDetailSection
  onSelect?: (section: MatchDetailSection) => void
  renderLink?: (section: MatchDetailSection, content: ReactNode) => ReactElement
}

export function MatchDetailsNavigation({ active, onSelect, renderLink, label }: Props) {
  const { t } = useTranslation()
  return <div className="grid grid-cols-3 gap-1 rounded-xl border bg-card p-1" role="group" aria-label={label ?? t('tournamentDetails.sections')}>
    {sections.map(({ id, icon: Icon }) => {
      const content = <><Icon className="size-4 shrink-0" /><span className="truncate">{t(`tournamentDetails.${id}`)}</span></>
      return <Button key={id} asChild={!!renderLink} variant="ghost" aria-current={!renderLink && active === id ? 'page' : undefined}
        onClick={renderLink ? undefined : () => onSelect?.(id)}
        className="h-auto min-h-11 min-w-0 flex-col gap-1 px-0.5 py-2 text-[10px] sm:flex-row sm:gap-2 sm:text-sm aria-[current=page]:bg-primary aria-[current=page]:text-primary-foreground aria-[current=page]:pointer-events-none aria-[current=page]:hover:bg-primary aria-[current=page]:hover:text-primary-foreground dark:aria-[current=page]:hover:bg-primary aria-[current=page]:active:translate-y-0 aria-[current=page]:cursor-default">
        {renderLink ? renderLink(id, content) : content}
      </Button>
    })}
  </div>
}
