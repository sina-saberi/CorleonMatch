import { cn } from '@/lib/utils'

export function CardBannerEffect({ className }: { className?: string }) {
  return <svg viewBox="0 0 100 160" preserveAspectRatio="none" fill="none" aria-hidden="true" focusable="false" className={cn('text-primary', className)}>
    <path d="M100 58V160H28Z" fill="currentColor" fillOpacity="0.08" />
    <path d="M100 45V58L28 160H19Z" fill="currentColor" fillOpacity="0.65" />
    <path d="M100 72V78L45 160H40Z" fill="currentColor" fillOpacity="0.3" />
  </svg>
}
