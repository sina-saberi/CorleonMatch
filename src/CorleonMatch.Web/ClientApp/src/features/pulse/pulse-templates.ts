import type { TFunction } from 'i18next'
import type { PulseSummary } from './pulse-summary'

export type PulseTemplateId = 'feature-update' | 'maintenance'

const paragraph = (text: string, bold = false): PulseSummary => ({
  type: 'paragraph', content: [{ type: 'text', text, ...(bold ? { marks: [{ type: 'bold' }] } : {}) }],
})
const list = (items: string[]): PulseSummary => ({
  type: 'bulletList', content: items.map(text => ({ type: 'listItem', content: [paragraph(text)] })),
})

export function createPulseTemplate(id: PulseTemplateId, t: TFunction): { title: string; summary: PulseSummary } {
  // Announcement content is Persian regardless of the administrator's UI language.
  const language = { lng: 'fa' } as const
  if (id === 'feature-update') return {
    title: t('pulse.featureTemplateTitle', language),
    summary: { type: 'doc', content: [
      paragraph(t('pulse.featureTemplateIntro', language)),
      list([t('pulse.featureTemplateFirst', language), t('pulse.featureTemplateSecond', language), t('pulse.featureTemplateThird', language)]),
      paragraph(t('pulse.featureTemplateOutro', language)),
    ] },
  }
  return {
    title: t('pulse.maintenanceTemplateTitle', language),
    summary: { type: 'doc', content: [
      paragraph(t('pulse.maintenanceTemplateIntro', language)),
      paragraph(t('pulse.maintenanceTemplateHeading', language), true),
      list([t('pulse.maintenanceTemplateStart', language), t('pulse.maintenanceTemplateDuration', language), t('pulse.maintenanceTemplateAffected', language)]),
      paragraph(t('pulse.maintenanceTemplateOutro', language)),
    ] },
  }
}
