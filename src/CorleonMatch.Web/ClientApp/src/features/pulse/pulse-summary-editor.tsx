import { useState } from 'react'
import { EditorContent, useEditor, useEditorState } from '@tiptap/react'
import StarterKit from '@tiptap/starter-kit'
import { Bold, Italic, Underline, Strikethrough, List, ListOrdered, Link2, Unlink, Undo2, Redo2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { summaryCharacterLimit, summaryLink, summaryText, type PulseSummary } from './pulse-summary'

export default function PulseSummaryEditor({ value, onChange, id }: { value: PulseSummary; onChange: (value: PulseSummary) => void; id: string }) {
  const { t, i18n } = useTranslation()
  const [linkOpen, setLinkOpen] = useState(false)
  const [url, setUrl] = useState('')
  const editor = useEditor({
    injectCSS: false,
    extensions: [StarterKit.configure({
      heading: false, blockquote: false, code: false, codeBlock: false, horizontalRule: false,
      dropcursor: false, gapcursor: false, trailingNode: false,
      paragraph: { HTMLAttributes: { class: 'my-2 first:mt-0 last:mb-0' } },
      bulletList: { HTMLAttributes: { class: 'my-2 list-disc ps-6' } },
      orderedList: { HTMLAttributes: { class: 'my-2 list-decimal ps-6' } },
      listItem: { HTMLAttributes: { class: 'my-1' } },
      link: {
        openOnClick: false, defaultProtocol: 'https',
        isAllowedUri: url => summaryLink(url) !== null,
        HTMLAttributes: { class: 'text-primary underline underline-offset-2', rel: 'noopener noreferrer' },
      },
    })],
    content: value,
    editorProps: { attributes: {
      id, dir: 'auto', role: 'textbox', 'aria-multiline': 'true', 'aria-labelledby': `${id}-label`, 'aria-describedby': `${id}-count`,
      class: 'min-h-32 max-h-64 overflow-y-auto px-3 py-2 text-sm whitespace-pre-wrap wrap-break-word outline-none',
    } },
    onUpdate: ({ editor }) => onChange(editor.getJSON()),
  })
  const state = useEditorState({ editor, selector: ({ editor }) => editor ? {
    bold: editor.isActive('bold'), italic: editor.isActive('italic'), underline: editor.isActive('underline'),
    strike: editor.isActive('strike'), bulletList: editor.isActive('bulletList'), orderedList: editor.isActive('orderedList'),
    link: editor.isActive('link'), undo: editor.can().undo(), redo: editor.can().redo(),
  } : null })
  const length = summaryText(value).length
  const language = resolveLanguage(i18n.resolvedLanguage)
  const safeUrl = summaryLink(url)
  if (!editor || !state) return <p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>
  const tools = [
    { key: 'bold', icon: Bold, active: state.bold, run: () => editor.chain().focus().toggleBold().run() },
    { key: 'italic', icon: Italic, active: state.italic, run: () => editor.chain().focus().toggleItalic().run() },
    { key: 'underline', icon: Underline, active: state.underline, run: () => editor.chain().focus().toggleUnderline().run() },
    { key: 'strike', icon: Strikethrough, active: state.strike, run: () => editor.chain().focus().toggleStrike().run() },
    { key: 'bulletList', icon: List, active: state.bulletList, run: () => editor.chain().focus().toggleBulletList().run() },
    { key: 'orderedList', icon: ListOrdered, active: state.orderedList, run: () => editor.chain().focus().toggleOrderedList().run() },
  ] as const
  return <div className="grid gap-1.5">
    <div className="rounded-lg border border-input focus-within:border-ring focus-within:ring-2 focus-within:ring-ring/50" aria-invalid={length > summaryCharacterLimit}>
      <div role="group" aria-label={t('pulse.formatting')} className="flex flex-wrap gap-1 border-b bg-muted/30 p-1.5">
        {tools.map(({ key, icon: Icon, active, run }) => <Button key={key} type="button" variant={active ? 'secondary' : 'ghost'} size="icon-sm" aria-label={t(`pulse.${key}`)} title={t(`pulse.${key}`)} aria-pressed={active} onMouseDown={event => event.preventDefault()} onClick={run}><Icon /></Button>)}
        <Popover open={linkOpen} onOpenChange={open => { setLinkOpen(open); if (open) setUrl(String(editor.getAttributes('link').href ?? '')) }}>
          <PopoverTrigger asChild><Button type="button" variant={state.link ? 'secondary' : 'ghost'} size="icon-sm" aria-label={t('pulse.editLink')} title={t('pulse.editLink')} aria-pressed={state.link} onMouseDown={event => event.preventDefault()}><Link2 /></Button></PopoverTrigger>
          <PopoverContent className="grid gap-3" align="start" onCloseAutoFocus={event => { event.preventDefault(); editor.commands.focus() }}>
            <Label htmlFor={`${id}-link`}>{t('pulse.linkUrl')}</Label>
            <Input id={`${id}-link`} type="url" dir="ltr" placeholder="https://" value={url} aria-invalid={!!url && !safeUrl} aria-describedby={url && !safeUrl ? `${id}-link-error` : undefined} onChange={event => setUrl(event.target.value)} />
            {url && !safeUrl && <p id={`${id}-link-error`} className="text-xs text-destructive">{t('pulse.invalidLink')}</p>}
            <Button type="button" disabled={!safeUrl} onClick={() => { if (safeUrl) { editor.chain().focus().extendMarkRange('link').setLink({ href: safeUrl }).run(); setLinkOpen(false) } }}>{t('pulse.applyLink')}</Button>
          </PopoverContent>
        </Popover>
        <Button type="button" variant="ghost" size="icon-sm" disabled={!state.link} aria-label={t('pulse.removeLink')} title={t('pulse.removeLink')} onMouseDown={event => event.preventDefault()} onClick={() => editor.chain().focus().extendMarkRange('link').unsetLink().run()}><Unlink /></Button>
        <Button type="button" variant="ghost" size="icon-sm" disabled={!state.undo} aria-label={t('pulse.undo')} title={t('pulse.undo')} onMouseDown={event => event.preventDefault()} onClick={() => editor.chain().focus().undo().run()}><Undo2 /></Button>
        <Button type="button" variant="ghost" size="icon-sm" disabled={!state.redo} aria-label={t('pulse.redo')} title={t('pulse.redo')} onMouseDown={event => event.preventDefault()} onClick={() => editor.chain().focus().redo().run()}><Redo2 /></Button>
      </div>
      <EditorContent editor={editor} />
    </div>
    <p id={`${id}-count`} role="status" className={length > summaryCharacterLimit ? 'text-xs text-destructive' : 'text-end text-xs text-muted-foreground'}>{t(length > summaryCharacterLimit ? 'pulse.summaryTooLong' : 'pulse.summaryCount', { countText: formatNumber(length, language), limit: formatNumber(summaryCharacterLimit, language) })}</p>
  </div>
}
