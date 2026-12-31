import { lazy, Suspense, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Plus, Trash2 } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import type { PulseItem, PulseType } from './pulse-data'
import { useSavePulseDraft } from './pulse-queries'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import { LocalizedDatePicker } from '@/components/molecules/localized-date-picker'
import { LocalizedTimePicker } from '@/components/molecules/localized-time-picker'
import { localInputToUtcParts, utcPartsToLocalInput } from '@/lib/date-time'
import { plainSummary, summaryCharacterLimit, summaryText } from './pulse-summary'
import { createPulseTemplate, type PulseTemplateId } from './pulse-templates'

const PulseSummaryEditor = lazy(() => import('./pulse-summary-editor'))

export function PulseDraftDialog({ type, onClose, initial, template }: { type: PulseType; onClose: () => void; initial?: PulseItem; template?: PulseTemplateId }) {
  const { t, i18n } = useTranslation()
  const navigate = useNavigate()
  const save = useSavePulseDraft(initial?.id)
  const defaults = !initial && template ? createPulseTemplate(template, t) : undefined
  const [title, setTitle] = useState(initial?.title ?? defaults?.title ?? '')
  const [summary, setSummary] = useState(() => initial?.summary ?? defaults?.summary ?? plainSummary())
  const [website, setWebsite] = useState(initial?.website ?? true)
  const [telegram, setTelegram] = useState(initial?.telegram ?? false)
  const [autoOpen, setAutoOpen] = useState(initial?.autoOpen ?? false)
  const [allowVoteChanges, setAllowVoteChanges] = useState(initial?.allowVoteChanges ?? false)
  const [closingEnabled, setClosingEnabled] = useState(!!initial?.closingDate)
  const [closingDate, setClosingDate] = useState(() => utcPartsToLocalInput(initial?.closingDate, initial?.closingTime).date)
  const [closingTime, setClosingTime] = useState(() => utcPartsToLocalInput(initial?.closingDate, initial?.closingTime).time)
  const closing = closingEnabled ? localInputToUtcParts(closingDate, closingTime) : undefined
  const [answers, setAnswers] = useState(() => initial?.answers.map(answer => ({ id: answer.id, text: answer.text })) ?? [
    { id: crypto.randomUUID(), text: '' },
    { id: crypto.randomUUID(), text: '' },
  ])
  const trimmedAnswers = answers.map(answer => ({ ...answer, text: answer.text.trim() }))
  const validAnswers = type !== 'poll' || (trimmedAnswers.length >= 2 && trimmedAnswers.every(answer => !!answer.text) && new Set(trimmedAnswers.map(answer => answer.text.toLocaleLowerCase())).size === trimmedAnswers.length)
  const language = resolveLanguage(i18n.resolvedLanguage)
  const validSummary = summaryText(summary).length <= summaryCharacterLimit
  return <Dialog open onOpenChange={open => { if (!open && !save.isPending) onClose() }}>
    <DialogContent showCloseButton={false} className="max-h-[90dvh] overflow-y-auto sm:max-w-lg">
      <DialogHeader><DialogTitle>{t(initial ? 'pulse.edit' : type === 'poll' ? 'pulse.newPoll' : 'pulse.newAnnouncement')}</DialogTitle><DialogDescription>{t('pulse.draftDescription')}</DialogDescription></DialogHeader>
      <form className="grid gap-4" onSubmit={async event => {
        event.preventDefault()
        if (!title.trim() || !validAnswers || !validSummary || closingEnabled && !closing) return
        try {
          const result = await save.mutateAsync({ title: title.trim(), summaryJson: JSON.stringify(summary), type, website, telegram, answers: type === 'poll' ? trimmedAnswers.map(answer => answer.text) : [], autoOpen: website && autoOpen, allowVoteChanges, closingDate: closing?.date ?? null, closingTime: closing?.time ?? null, version: initial?.version ?? null })
          onClose()
          navigate(`/pulse/${result.id}`)
        } catch { /* Mutation error is displayed below. */ }
      }}>
        <div className="grid gap-2"><Label htmlFor="pulse-title">{t(type === 'poll' ? 'pulse.question' : 'pulse.contentTitle')}</Label><Input id="pulse-title" dir="auto" autoFocus required maxLength={180} value={title} onChange={event => setTitle(event.target.value)} /></div>
        <div className="grid gap-2"><Label id="pulse-summary-label" htmlFor="pulse-summary">{t('pulse.summary')}</Label><Suspense fallback={<p role="status" className="text-sm text-muted-foreground">{t('common.loading')}</p>}><PulseSummaryEditor id="pulse-summary" value={summary} onChange={setSummary} /></Suspense></div>
        {type === 'poll' && <fieldset className="grid gap-3" aria-describedby="pulse-answers-help">
          <legend className="sr-only">{t('pulse.answers')}</legend>
          <div className="flex items-center justify-between gap-4">
            <div className="min-w-0">
              <p aria-hidden="true" className="text-sm font-medium">{t('pulse.answers')}</p>
              <p id="pulse-answers-help" className="mt-1 text-xs text-muted-foreground">{t('pulse.answersHelp')}</p>
            </div>
            <Button type="button" size="icon" className="shrink-0" aria-label={t('pulse.addAnswer')} title={t('pulse.addAnswer')} disabled={answers.length >= 10 || save.isPending} onClick={() => setAnswers(current => [...current, { id: crypto.randomUUID(), text: '' }])}><Plus /></Button>
          </div>
          {answers.map((answer, index) => {
            const number = formatNumber(index + 1, language)
            return <div key={answer.id} className="flex items-center gap-2">
              <Label htmlFor={`pulse-answer-${answer.id}`} className="sr-only">{t('pulse.answerNumber', { number })}</Label>
              <span aria-hidden="true" className="w-5 shrink-0 text-center text-xs text-muted-foreground tabular-nums">{number}</span>
              <Input id={`pulse-answer-${answer.id}`} required maxLength={180} value={answer.text} placeholder={t('pulse.answerNumber', { number })} onChange={event => setAnswers(current => current.map(value => value.id === answer.id ? { ...value, text: event.target.value } : value))} />
              <Button type="button" variant="ghost" size="icon" className="shrink-0" disabled={answers.length <= 2 || save.isPending} aria-label={t('pulse.removeAnswer', { number })} onClick={() => setAnswers(current => current.filter(value => value.id !== answer.id))}><Trash2 className="size-4" /></Button>
            </div>
          })}
          <div className="flex items-center justify-between gap-3"><Label htmlFor="pulse-vote-changes">{t('pulse.allowVoteChanges')}</Label><Switch id="pulse-vote-changes" checked={allowVoteChanges} onChange={event => setAllowVoteChanges(event.target.checked)} /></div>
          {!validAnswers && answers.some(answer => answer.text.trim()) && <p role="status" className="text-xs text-destructive">{t('pulse.invalidAnswers')}</p>}
        </fieldset>}
        <fieldset className="flex flex-wrap gap-5 rounded-lg border p-3"><legend className="px-1 text-xs text-muted-foreground">{t('pulse.channels')}</legend>
          <div className="flex items-center gap-2"><Switch id="pulse-website" checked={website} onChange={event => setWebsite(event.target.checked)} /><Label htmlFor="pulse-website">{t('pulse.website')}</Label></div>
          <div className="flex items-center gap-2"><Switch id="pulse-telegram" checked={telegram} onChange={event => setTelegram(event.target.checked)} /><Label htmlFor="pulse-telegram">{t('pulse.telegram')}</Label></div>
        </fieldset>
        {website && <div className="flex items-center justify-between gap-4 rounded-lg border p-3">
          <div className="min-w-0"><Label htmlFor="pulse-auto-open">{t('pulse.autoOpen')}</Label><p id="pulse-auto-open-help" className="mt-1 text-xs text-muted-foreground">{t('pulse.autoOpenHelp')}</p></div>
          <Switch id="pulse-auto-open" checked={autoOpen} onChange={event => setAutoOpen(event.target.checked)} aria-describedby="pulse-auto-open-help" />
        </div>}
        <div className="grid gap-3 rounded-lg border p-3">
          <div className="flex items-center justify-between gap-3"><Label htmlFor="pulse-closing">{t('pulse.deadline')}</Label><Switch id="pulse-closing" checked={closingEnabled} onChange={event => setClosingEnabled(event.target.checked)} /></div>
          {closingEnabled && <div className="grid grid-cols-2 gap-3"><div className="grid gap-2"><Label htmlFor="pulse-closing-date">{t('pulse.closingDate')}</Label><LocalizedDatePicker id="pulse-closing-date" value={closingDate} onChange={setClosingDate} /></div><div className="grid gap-2"><Label htmlFor="pulse-closing-time">{t('pulse.closingTime')}</Label><LocalizedTimePicker id="pulse-closing-time" value={closingTime} onChange={setClosingTime} /></div></div>}
        </div>
        {save.isError && <p role="alert" className="text-sm text-destructive">{t('pulse.operationFailed')}</p>}
        <DialogFooter><Button type="button" variant="outline" disabled={save.isPending} onClick={onClose}>{t('pulse.cancel')}</Button><Button type="submit" disabled={save.isPending || !title.trim() || !validAnswers || !validSummary || closingEnabled && !closing}>{t('pulse.saveDraft')}</Button></DialogFooter>
      </form>
    </DialogContent>
  </Dialog>
}
