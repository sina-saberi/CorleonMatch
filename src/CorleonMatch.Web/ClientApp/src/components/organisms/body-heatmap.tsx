import { useId, type ReactNode } from 'react'
import { silhouetteRegions, type SilhouetteRegion } from '@/constants/body-regions'

// Anatomical left is the viewer's right in this front-facing projection.
const paths: Record<SilhouetteRegion, string> = {
  Head: 'M100 8 C83 8 79 21 81 36 C82 44 87 49 90 51 L90 58 L110 58 L110 51 C115 48 118 42 119 35 C121 19 115 8 100 8 Z',
  Chest: 'M89 61 L111 61 L126 67 L126 113 L74 113 L74 67 Z',
  Stomach: 'M75 116 L125 116 L121 144 L126 165 L104 171 L100 164 L96 171 L74 165 L79 144 Z',
  RightArm: 'M70 68 L61 72 L53 104 L44 140 L38 159 C36 167 41 172 46 168 L55 149 L65 119 L72 94 Z',
  LeftArm: 'M130 68 L139 72 L147 104 L156 140 L162 159 C164 167 159 172 154 168 L145 149 L135 119 L128 94 Z',
  RightLeg: 'M75 169 L96 175 L97 215 L94 250 L93 280 L91 303 L74 303 L73 296 L78 277 L76 249 L72 215 Z',
  LeftLeg: 'M125 169 L104 175 L103 215 L106 250 L107 280 L109 303 L126 303 L127 296 L122 277 L124 249 L128 215 Z',
}

export interface BodyHeatmapRegion {
  id: SilhouetteRegion
  label: string
  value: number | null
  description: string
}

interface BodyHeatmapProps {
  regions: readonly BodyHeatmapRegion[]
  selected: SilhouetteRegion
  onSelect: (region: SilhouetteRegion) => void
  help?: ReactNode
  labels: { title: string; legend: string; low: string; high: string; zero: string; unavailable: string }
}

/** Keyboard, pointer and touch body-region selection with continuous relative heat intensity. */
export function BodyHeatmap({ regions, selected, onSelect, labels, help }: BodyHeatmapProps) {
  const id = useId()
  const maximum = Math.max(0, ...regions.flatMap(r => r.value == null ? [] : [r.value]))
  return <figure className="flex min-w-0 flex-col items-center gap-3">
    {help && <div className="flex w-full max-w-64 justify-end">{help}</div>}
    <svg viewBox="0 0 200 312" role="group" aria-label={labels.title} direction="ltr" className="h-80 w-full max-w-64">
      <title>{labels.title}</title>
      <defs><pattern id={id + '-missing'} width="6" height="6" patternUnits="userSpaceOnUse"><path d="M0 6 L6 0" className="stroke-muted-foreground" strokeWidth="1"/></pattern></defs>
      {silhouetteRegions.map(region => {
        const row = regions.find(r => r.id === region)
        const available = row?.value != null
        return <g key={region} role="button" tabIndex={0} aria-pressed={selected === region}
          aria-label={row?.description ?? labels.unavailable}
          onPointerEnter={event => { if (event.pointerType === 'mouse') onSelect(region) }}
          onClick={() => onSelect(region)} onFocus={() => onSelect(region)}
          onKeyDown={event => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); onSelect(region) } }}
          className="cursor-pointer outline-none focus-visible:stroke-foreground focus-visible:stroke-2">
          <title>{row?.description ?? labels.unavailable}</title>
          <path d={paths[region]} className="fill-muted stroke-border"/>
          <path d={paths[region]} fill={available ? 'var(--primary)' : `url(#${id}-missing)`}
            fillOpacity={available ? maximum > 0 ? row.value! / maximum : 0 : 1}
            className={selected === region ? 'stroke-foreground' : 'stroke-border'}
            strokeWidth={selected === region ? 2 : 1} strokeDasharray={available ? undefined : '3 2'}/>
        </g>
      })}
    </svg>
    <figcaption className="flex w-full max-w-64 flex-col gap-2 text-xs text-muted-foreground">
      <span>{labels.legend}</span>
      <svg viewBox="0 0 200 10" role="img" aria-label={labels.low + ' – ' + labels.high} className="h-2.5 w-full" direction="ltr">
        <defs><linearGradient id={id + '-heat'}><stop offset="0" stopColor="var(--primary)" stopOpacity="0"/><stop offset="1" stopColor="var(--primary)"/></linearGradient></defs>
        <rect width="200" height="10" rx="3" className="fill-muted"/><rect width="200" height="10" rx="3" fill={`url(#${id}-heat)`}/>
      </svg>
      <div className="flex justify-between" dir="ltr"><span>{labels.low}</span><span>{labels.high}</span></div>
      <span>{labels.zero}</span><span>{labels.unavailable}</span>
    </figcaption>
  </figure>
}
