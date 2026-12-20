import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { PlayerAvatarImage } from '@/components/molecules/player-avatar-image'
import { cn } from '@/lib/utils'

type PlayerIdentityProps = {
  name: string
  playerId: string
  avatar?: string
  variant?: 'compact' | 'row'
  trailing?: ReactNode
  className?: string
}

export function PlayerIdentity({ name, playerId, avatar, variant = 'compact', trailing, className }: PlayerIdentityProps) {
  const classes=cn('flex min-w-0 items-center gap-2 rounded-lg border border-transparent text-sm font-medium transition-colors hover:border-white/10 hover:bg-white/8 active:bg-white/15 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary motion-reduce:transition-none', variant === 'row' ? 'w-full border-border bg-background/20 p-2' : 'w-fit max-w-full px-2 py-1', className)
  const content=<>
    <PlayerAvatarImage playerId={playerId} name={name} src={avatar} />
    <span className="min-w-0 flex-1 truncate text-start"><bdi dir="auto">{name}</bdi></span>
    {trailing && <span className="ms-auto shrink-0">{trailing}</span>}
  </>
  return <Link to={'/players/' + encodeURIComponent(playerId)} draggable={false} className={classes}>{content}</Link>
}
