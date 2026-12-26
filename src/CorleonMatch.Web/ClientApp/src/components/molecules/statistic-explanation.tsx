import { useState, type ReactElement } from 'react'
import { CircleHelp } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Tooltip, TooltipTrigger, TooltipContent, TooltipProvider } from '@/components/ui/tooltip'
import { Popover, PopoverTrigger, PopoverContent } from '@/components/ui/popover'

export function StatisticExplanation({ label, explanation, trigger }: { label:string; explanation:string; trigger?:ReactElement }) {
  const [hover,setHover]=useState(false)
  const [expanded,setExpanded]=useState(false)
  return <TooltipProvider><Popover open={expanded} onOpenChange={setExpanded}>
    <Tooltip open={hover&&!expanded} onOpenChange={setHover}>
      <PopoverTrigger asChild><TooltipTrigger asChild>{trigger??<Button type="button" size="icon" variant="ghost" className="size-5 shrink-0 rounded-full p-0 text-muted-foreground" aria-label={label} aria-description={explanation}><CircleHelp className="size-3.5"/></Button>}</TooltipTrigger></PopoverTrigger>
      <TooltipContent>{explanation}</TooltipContent>
    </Tooltip>
    <PopoverContent className="w-64 text-xs" aria-label={label}>{explanation}</PopoverContent>
  </Popover></TooltipProvider>
}
