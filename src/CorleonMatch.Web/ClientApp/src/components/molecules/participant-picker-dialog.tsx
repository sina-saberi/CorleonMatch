import { useEffect, useState, type ReactElement, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { BottomSheet } from '@/components/molecules/bottom-sheet'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'

type Props = {
  trigger: ReactElement
  title: string
  description: string
  open: boolean
  onOpenChange: (open: boolean) => void
  children: ReactNode
}

export function ParticipantPickerDialog({ trigger, title, description, open, onOpenChange, children }: Props) {
  const { i18n } = useTranslation()
  const [mobile, setMobile] = useState(() => typeof window !== 'undefined' && !window.matchMedia('(min-width: 40rem)').matches)
  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 40rem)')
    const update = () => setMobile(!desktop.matches)
    desktop.addEventListener('change', update)
    return () => desktop.removeEventListener('change', update)
  }, [])

  if (mobile) return <BottomSheet trigger={trigger} title={title} open={open} onOpenChange={onOpenChange}>
    <div dir={i18n.dir()}>
      <p className="mb-3 text-start text-sm text-muted-foreground">{description}</p>
      {children}
    </div>
  </BottomSheet>

  return <Dialog open={open} onOpenChange={onOpenChange}>
    <DialogTrigger asChild>{trigger}</DialogTrigger>
    <DialogContent dir={i18n.dir()} showCloseButton={false} className="dark max-h-[85dvh] overflow-y-auto sm:max-w-lg">
      <DialogHeader>
        <DialogTitle className="text-start">{title}</DialogTitle>
        <DialogDescription className="text-start">{description}</DialogDescription>
      </DialogHeader>
      {children}
    </DialogContent>
  </Dialog>
}
