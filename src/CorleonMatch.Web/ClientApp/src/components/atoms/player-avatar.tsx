import { useState } from 'react'

import { cn } from '@/lib/utils'

type PlayerAvatarProps = { name: string; src?: string; className?: string }

export function PlayerAvatar({ name, src, className }: PlayerAvatarProps) {
  const [failedSource, setFailedSource] = useState<string>()
  const words = name.trim().split(/\s+/).filter(Boolean)
  const initials = (words.length > 1 ? words.slice(0, 2).map(word => Array.from(word)[0]).join('') : Array.from(words[0] ?? '').slice(0, 2).join('')).toUpperCase() || '?'
  return <span aria-hidden="true" className={cn("grid size-8 shrink-0 place-items-center overflow-hidden rounded-full border bg-muted text-[10px] font-semibold text-muted-foreground",className)}>
    {src && failedSource !== src ? <img src={src} alt="" className="size-full object-cover" onError={() => setFailedSource(src)} /> : initials}
  </span>
}
