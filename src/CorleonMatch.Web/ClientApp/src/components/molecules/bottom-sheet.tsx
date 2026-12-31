import type { ReactElement, ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { X } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Sheet, SheetClose, SheetContent, SheetTitle, SheetTrigger } from '@/components/ui/sheet'

type BottomSheetProps = {
  trigger: ReactElement
  title: string
  children: ReactNode
  open?: boolean
  onOpenChange?: (open: boolean) => void
  onCloseAutoFocus?: (event: Event) => void
}

export function BottomSheet({ trigger, title, children, open, onOpenChange, onCloseAutoFocus }: BottomSheetProps) {
  const { t } = useTranslation()

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetTrigger asChild>{trigger}</SheetTrigger>
      <SheetContent side="bottom" showCloseButton={false} aria-describedby={undefined} onCloseAutoFocus={onCloseAutoFocus}
        className="dark mx-auto max-h-[85dvh] w-full max-w-md gap-0 overflow-hidden rounded-t-2xl border-x bg-card text-card-foreground">
        <div className="flex shrink-0 items-center justify-between gap-3 border-b px-4 py-3">
          <SheetTitle>{title}</SheetTitle>
          <SheetClose asChild>
            <Button variant="ghost" size="icon-lg" aria-label={t('common.close')} title={t('common.close')}>
              <X />
            </Button>
          </SheetClose>
        </div>
        <div className="min-h-0 overflow-y-auto [scrollbar-width:thin] overscroll-contain px-3 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))]">
          {children}
        </div>
      </SheetContent>
    </Sheet>
  )
}
