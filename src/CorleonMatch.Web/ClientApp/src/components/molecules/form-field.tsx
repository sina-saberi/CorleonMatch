import type { ReactNode } from 'react'
import { Field, FieldLabel, FieldError, FieldDescription } from '@/components/ui/field'

type Props = { id: string; label: string; error?: string; description?: string; children: ReactNode }

export function FormField({ id, label, error, description, children }: Props) {
  return <Field data-invalid={!!error} className="min-w-0 gap-1.5">
    <FieldLabel htmlFor={id}>{label}</FieldLabel>
    {children}
    {description && <FieldDescription>{description}</FieldDescription>}
    <FieldError id={id + '-error'}>{error}</FieldError>
  </Field>
}
