import type { AppLanguage } from '@/localization/i18n'

const themes = {
  en: {
    first: ['Iron', 'Silent', 'Crimson', 'Black', 'Northern', 'Desert', 'Obsidian', 'Steel', 'Midnight', 'Phantom', 'Winter', 'Grey', 'Golden', 'Broken', 'Shadow', 'Eternal', 'Hidden', 'Storm', 'Granite', 'Silver', 'Amber', 'Sable', 'Ashen', 'Royal'],
    second: ['Spear', 'Citadel', 'Sentinel', 'Vanguard', 'Falcon', 'Thunder', 'Horizon', 'Bastion', 'Dagger', 'Shield', 'Phoenix', 'Eagle', 'Tempest', 'Frontier', 'Watchtower', 'Hammer', 'Trident', 'Sabre', 'Glacier', 'Raven', 'Crown', 'Fortress', 'Palisade', 'Aegis'],
  },
  fa: {
    first: ['آذرخش', 'ققنوس', 'سیمرغ', 'شاهین', 'عقاب', 'دماوند', 'البرز', 'زاگرس', 'آرش', 'کاوه', 'سپهر', 'تندر', 'صاعقه', 'سپر', 'دژ', 'شمشیر', 'فولاد', 'پولاد', 'صخره', 'شهاب', 'پارس', 'سروش', 'آریا', 'هما'],
    second: ['آهنین', 'خاموش', 'سرخ', 'سیاه', 'کوهستان', 'سپیده‌دم', 'شبانه', 'پنهان', 'شمال', 'جنوب', 'صحرا', 'سایه', 'زمستان', 'سنگی', 'پایدار', 'نقره‌ای', 'طلایی', 'استوار', 'آسمانی', 'بی‌نشان', 'سربلند', 'پیشرو', 'توفان', 'افق'],
  },
} as const

const storageKey = 'corleonmatch.generated-tournament-names.v1'
const sessionHistory = new Set<string>()
const normalize = (name: string) => name.normalize('NFKC').trim().replace(/\s+/g, ' ').toLocaleLowerCase().replace(/ي/g, 'ی').replace(/ك/g, 'ک')

function history() {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(storageKey) ?? '[]')
    if (Array.isArray(saved)) for (const name of saved) if (typeof name === 'string') sessionHistory.add(normalize(name))
  } catch {
    // Keep duplicate prevention in memory if storage is unavailable.
  }
  return sessionHistory
}

function remember(name: string) {
  sessionHistory.add(normalize(name))
  try { localStorage.setItem(storageKey, JSON.stringify([...sessionHistory])) } catch { /* In-memory history remains available. */ }
  return name
}

export function generateTournamentName(language: AppLanguage, excluded: readonly string[] = []): string {
  const used = new Set([...history(), ...excluded.map(normalize)])
  const { first, second } = themes[language]
  const prefix = language === 'fa' ? 'عملیات' : 'Operation'
  const candidates = first.flatMap(a => second.map(b => prefix + ' ' + a + ' ' + b))
  const available = candidates.filter(name => !used.has(normalize(name)))
  if (available.length) return remember(available[Math.floor(Math.random() * available.length)])

  // If every combination has been used, add a unique edition rather than repeat a name.
  const base = candidates[Math.floor(Math.random() * candidates.length)]
  let edition = 2
  const suffix = (n: number) => language === 'fa' ? new Intl.NumberFormat('fa-IR-u-nu-arabext', { useGrouping: false }).format(n) : String(n)
  while (used.has(normalize(base + ' ' + suffix(edition)))) edition++
  return remember(base + ' ' + suffix(edition))
}
