import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'

/** Accessible, theme-aware switch for boolean settings. */
export function Switch({ className, ...props }: Omit<ComponentProps<'input'>, 'type' | 'role'>) {
  return <span className={cn('relative inline-flex h-6 w-11 shrink-0', className)}>
    <input {...props} type="checkbox" role="switch" className="peer absolute inset-0 z-10 m-0 size-full cursor-pointer opacity-0 disabled:cursor-not-allowed" />
    <span aria-hidden="true" className="absolute inset-0 rounded-full border border-border bg-muted transition-colors duration-200 peer-checked:border-primary peer-checked:bg-primary peer-focus-visible:ring-2 peer-focus-visible:ring-ring peer-focus-visible:ring-offset-2 peer-focus-visible:ring-offset-background peer-disabled:opacity-50 motion-reduce:transition-none" />
    <span aria-hidden="true" className="pointer-events-none absolute start-[3px] top-[3px] size-[18px] rounded-full bg-muted-foreground transition-[inset-inline-start,background-color] duration-200 ease-in-out peer-checked:start-[23px] peer-checked:bg-primary-foreground peer-disabled:opacity-50 motion-reduce:transition-none" />
  </span>
}
