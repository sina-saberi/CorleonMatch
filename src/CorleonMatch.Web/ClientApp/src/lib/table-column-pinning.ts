import { cn } from '@/lib/utils'

export type ColumnPin = 'start' | 'end'

/** Keep marked columns visible during horizontal scrolling at any viewport width. */
export function columnPinClassName(pin?: ColumnPin, className?: string, header = false): string {
  return cn(className, pin && [
    'sticky bg-card shadow-sm',
    header ? 'z-20' : 'z-10',
    pin === 'start' ? 'start-0' : 'end-0',
  ])
}
