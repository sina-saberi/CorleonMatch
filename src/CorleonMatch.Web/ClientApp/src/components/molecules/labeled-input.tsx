import type { ComponentProps } from 'react'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

type LabeledInputProps = ComponentProps<typeof Input> & {
  id: string
  label: string
}

export function LabeledInput({ label, id, ...props }: LabeledInputProps) {
  return (
    <div className="flex flex-col gap-2">
      <Label htmlFor={id}>{label}</Label>
      <Input id={id} {...props} />
    </div>
  )
}
