import { useId, useRef, useState } from 'react'
import { CloudUpload, File, X } from 'lucide-react'
import { Button } from './button'
import { cn } from '@/lib/utils'

/** Single-file picker with keyboard-accessible browsing and drag and drop. */
export function FileDropzone({ file, onChange, accept, disabled, title, hint, browse, remove }: {
  file: File | null; onChange: (file: File | null) => void; accept?: string; disabled?: boolean
  title: string; hint: string; browse: string; remove: string
}) {
  const id = useId()
  const input = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)
  return <div className={cn('rounded-xl border border-dashed p-6 transition-colors', dragging ? 'border-primary bg-primary/10' : 'border-border bg-muted/20')}
    onDragOver={event => { event.preventDefault(); if (!disabled) setDragging(true) }}
    onDragLeave={event => { if (!event.currentTarget.contains(event.relatedTarget as Node)) setDragging(false) }}
    onDrop={event => { event.preventDefault(); setDragging(false); if (!disabled && event.dataTransfer.files[0]) onChange(event.dataTransfer.files[0]) }}>
    <input ref={input} id={id} type="file" accept={accept} disabled={disabled} className="hidden" onChange={event => { onChange(event.target.files?.[0] ?? null); event.target.value = '' }} />
    {file ? <div className="flex items-center gap-3">
      <File className="size-8 shrink-0 text-primary"/>
      <div className="min-w-0 flex-1"><p className="break-all font-medium" dir="ltr">{file.name}</p><p className="text-sm text-muted-foreground">{(file.size / 1048576).toFixed(2)} MB</p></div>
      <Button type="button" variant="ghost" size="icon" disabled={disabled} aria-label={remove} onClick={() => onChange(null)}><X className="size-4"/></Button>
    </div> : <div className="flex flex-col items-center gap-3 text-center">
      <div className="rounded-xl bg-primary/10 p-4"><CloudUpload className="size-8 text-primary"/></div>
      <div><p className="font-medium">{title}</p><p className="text-sm text-muted-foreground">{hint}</p></div>
      <Button type="button" variant="outline" disabled={disabled} onClick={() => input.current?.click()}>{browse}</Button>
    </div>}
  </div>
}
