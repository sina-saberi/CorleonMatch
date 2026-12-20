import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Pencil } from 'lucide-react'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { Button } from '@/components/ui/button'

type PlayerAvatarEditorProps = {
  name: string
  src?: string
  file: File | null
  onChange: (file: File | null) => void
  disabled: boolean
}

export function PlayerAvatarEditor({ name, src, file, onChange, disabled }: PlayerAvatarEditorProps) {
  const { t } = useTranslation()
  const input = useRef<HTMLInputElement>(null)
  const id = useId()
  const [preview, setPreview] = useState<{ file: File; url: string }>()
  const [error, setError] = useState(false)
  useEffect(() => {
    return () => { if (preview) URL.revokeObjectURL(preview.url) }
  }, [preview, file])

  return <div className="flex items-center gap-4">
    <div className="relative shrink-0">
      <PlayerAvatar name={name} src={file && preview?.file === file ? preview.url : src} className="size-24 text-2xl" />
      <Button type="button" size="icon-sm" disabled={disabled} onClick={() => input.current?.click()}
        className="absolute -end-1 -bottom-1 rounded-full border-2 border-card"
        aria-label={t('profile.editAvatar')} title={t('profile.editAvatar')} aria-controls={id}>
        <Pencil className="size-4" />
      </Button>
      <input ref={input} id={id} type="file" accept="image/png,image/jpeg,image/webp" className="hidden" disabled={disabled}
        aria-label={t('profile.editAvatar')} onChange={event => {
          const next = event.target.files?.[0]
          event.target.value = ''
          if (!next) return
          const invalid = !['image/png', 'image/jpeg', 'image/webp'].includes(next.type) || next.size > 2 * 1024 * 1024 || next.size === 0
          setError(invalid)
          setPreview(invalid ? undefined : { file: next, url: URL.createObjectURL(next) })
          onChange(invalid ? null : next)
        }} />
    </div>
    <div className="min-w-0 space-y-1">
      <p className="text-sm font-medium">{t('profile.avatar')}</p>
      <p className="text-xs text-muted-foreground">{t('profile.avatarHint')}</p>
      {file && <p role="status" className="text-xs text-muted-foreground">{t('profile.avatarUnsaved')}</p>}
      {error && <p role="alert" className="text-xs text-destructive">{t('profile.avatarInvalid')}</p>}
    </div>
  </div>
}
