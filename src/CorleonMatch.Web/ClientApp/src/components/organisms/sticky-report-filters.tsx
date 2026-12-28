import { useEffect, useRef, useState, type ReactNode, type RefObject } from 'react'
import { ChevronDown, SlidersHorizontal } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'

/** Shared reporting filter shell; preserves the existing mobile gesture-collapse behavior. */
export function StickyReportFilters({ id, label, scopeRef, children, embedded = false, sticky = true }: {
  id: string; label: string; scopeRef: RefObject<HTMLDivElement | null>; children: ReactNode; embedded?: boolean; sticky?: boolean
}) {
  const [open, setOpen] = useState(false)
  const panelRef = useRef<HTMLDivElement>(null)
  useEffect(() => {
    const page = scopeRef.current
    if (!page || !open) return
    let scroller: HTMLElement | null = page.parentElement
    while (scroller && !/(auto|scroll)/.test(getComputedStyle(scroller).overflowY)) scroller = scroller.parentElement
    const target = scroller ?? window
    let gestureUntil = 0
    const gesture = (event: Event) => {
      if (event.target instanceof Element && page.contains(event.target) &&
        !panelRef.current?.contains(event.target) && !event.target.closest('button, [role="listbox"], [role="dialog"]'))
        gestureUntil = performance.now() + 800
    }
    const close = () => { if (performance.now() < gestureUntil && window.matchMedia('(max-width: 767px)').matches) setOpen(false) }
    target.addEventListener('touchmove', gesture, { passive: true })
    target.addEventListener('wheel', gesture, { passive: true })
    target.addEventListener('scroll', close, { passive: true })
    return () => { target.removeEventListener('scroll', close); target.removeEventListener('touchmove', gesture); target.removeEventListener('wheel', gesture) }
  }, [open, scopeRef])
  const content = <>
      <Button type="button" variant="ghost" className="mx-2 h-11 justify-between md:hidden" aria-expanded={open} aria-controls={id} onClick={() => setOpen(value => !value)}>
        <span className="flex items-center gap-2"><SlidersHorizontal className="size-4"/>{label}</span><ChevronDown className={`size-4 transition-transform ${open ? 'rotate-180' : ''}`}/>
      </Button>
      <div id={id} className={`grid transition-[grid-template-rows,opacity] duration-300 ease-in-out motion-reduce:transition-none ${open ? 'grid-rows-[1fr] opacity-100' : 'grid-rows-[0fr] opacity-0'} md:grid-rows-[1fr] md:opacity-100`}>
        <div className="min-h-0 overflow-hidden"><CardContent className={`flex flex-col gap-3 pt-3 pb-4 md:pt-0 md:pb-0 ${open ? 'visible' : 'invisible'} md:visible`}>{children}</CardContent></div>
      </div>
  </>
  return <div ref={panelRef} className={embedded
    ? `${sticky ? 'sticky top-0 z-30 ' : ''}border-b bg-card pb-3`
    : sticky ? 'sticky -top-5 z-30 -mx-4 bg-background px-4 pt-5 pb-3' : 'bg-background'}>
    {embedded ? content : <Card className="gap-0 border bg-card py-0 shadow-sm ring-0 md:py-6">{content}</Card>}
  </div>
}
