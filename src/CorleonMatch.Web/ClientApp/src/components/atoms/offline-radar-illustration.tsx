import { cn } from '@/lib/utils'

export function OfflineRadarIllustration({ className }: { className?: string }) {
  return <svg viewBox="0 0 120 120" fill="none" aria-hidden="true" focusable="false" className={cn('h-full max-w-full aspect-square', className)}>
    <g stroke="currentColor" className="text-muted-foreground">
      <path d="M18 44H102M14 60H106M18 76H102M44 18V102M60 14V106M76 18V102" strokeOpacity="0.15" />
      <g strokeWidth="1.25" strokeOpacity="0.45">
        <circle cx="60" cy="60" r="16" />
        <circle cx="60" cy="60" r="31" />
        <circle cx="60" cy="60" r="46" />
      </g>
    </g>
    <g className="text-primary">
      <path d="M60 60V14A46 46 0 0 1 102 41Z" fill="currentColor" fillOpacity="0.1" />
      <path d="M60 60L102 41" stroke="currentColor" strokeWidth="1.5" strokeOpacity="0.8" strokeLinecap="round" />
      <circle cx="79" cy="37" r="2.5" fill="currentColor" fillOpacity="0.85" />
      <circle cx="44" cy="71" r="2" fill="currentColor" fillOpacity="0.45" />
      <circle cx="82" cy="77" r="2" fill="currentColor" fillOpacity="0.55" />
      <path d="M90 89V100M97 89V100" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
    </g>
    <circle cx="38" cy="42" r="1.75" fill="currentColor" className="text-muted-foreground/50" />
  </svg>
}
