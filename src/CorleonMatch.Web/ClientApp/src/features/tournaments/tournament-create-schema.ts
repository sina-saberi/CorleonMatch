import { z } from 'zod'
import moment from 'moment'
import { mapCatalog, weaponCatalog } from './tournament-catalog'
import type { AppLanguage } from '@/localization/i18n'
import { generateTournamentName } from './tournament-name-generator'
import { tournamentPreviews } from './tournament-preview-data'

const integer = (min: number, max: number) => z.number({ error: 'number' }).int('number').min(min, 'range').max(max, 'range')
export const tournamentCreateSchema = z.object({
  name: z.string().trim().min(1, 'required').max(100, 'length'),
  description: z.string().max(1000, 'length'),
  date: z.string().refine(value => moment(value, 'YYYY-MM-DD', true).isValid(), 'date'),
  time: z.string().regex(/^([01][0-9]|2[0-3]):[0-5][0-9]$/, 'time'),
  maps: z.array(z.string()).min(1, 'maps').refine(values => new Set(values).size === values.length && values.every(id => mapCatalog.some(map => map.id === id)), 'maps'),
  rounds: integer(2, 60).refine(value => value % 2 === 0, 'even'),
  switchAfter: integer(1, 59),
  capacity: integer(2, 32).refine(value => value % 2 === 0, 'even'),
  roundTime: integer(60, 540),
  buyTime: integer(0, 540),
  freezeTime: integer(0, 60),
  bombTime: integer(10, 90),
  startMoney: integer(800, 16000),
  friendlyFire: z.boolean(),
  warmup: z.object({
    enabled: z.boolean(),
    beforeEveryMap: z.boolean(),
    maps: z.array(z.string()).refine(values => new Set(values).size === values.length && values.every(id => mapCatalog.some(map => map.id === id)), 'maps'),
    friendlyFire: z.boolean(),
    allowedWeapons: z.array(z.string()).refine(values => new Set(values).size === values.length && values.every(id => weaponCatalog.some(weapon => weapon.id === id)), 'weapons'),
  }),
  restrictedWeapons: z.array(z.string()).refine(values => new Set(values).size === values.length && values.every(id => weaponCatalog.some(weapon => weapon.id === id)), 'weapons'),
}).superRefine((data, ctx) => {
  if (moment(data.date + ' ' + data.time, 'YYYY-MM-DD HH:mm', true).valueOf() <= Date.now()) ctx.addIssue({ code: 'custom', path: ['date'], message: 'future' })
  if (data.switchAfter >= data.rounds) ctx.addIssue({ code: 'custom', path: ['switchAfter'], message: 'half' })
  if (data.warmup.enabled && (data.warmup.maps.length === 0 || data.warmup.maps.length > data.maps.length)) ctx.addIssue({ code: 'custom', path: ['warmup', 'maps'], message: 'warmupMaps' })
  if (data.warmup.enabled && data.warmup.allowedWeapons.length === 0) ctx.addIssue({ code: 'custom', path: ['warmup', 'allowedWeapons'], message: 'warmupWeapons' })
  if (data.buyTime > data.roundTime) ctx.addIssue({ code: 'custom', path: ['buyTime'], message: 'buy' })
})

export type TournamentCreateValues = z.infer<typeof tournamentCreateSchema>

export function tournamentDefaults(language: AppLanguage): TournamentCreateValues {
  const now = moment()
  const date = now.clone().day(3).hour(18).minute(0).second(0)
  if (!date.isAfter(now)) date.add(7, 'days')
  return {
    name: generateTournamentName(language, tournamentPreviews.map(item => item.name)), description: '', date: date.format('YYYY-MM-DD'), time: '18:00',
    maps: ['de_dust2', 'de_inferno', 'de_mirage'], rounds: 16, switchAfter: 8, capacity: 10,
    roundTime: 180, buyTime: 30, freezeTime: 5, bombTime: 35, startMoney: 800,
    friendlyFire: true,
    warmup: { enabled: true, beforeEveryMap: true, maps: ['de_dust2', 'de_inferno', 'de_mirage'], friendlyFire: false, allowedWeapons: weaponCatalog.filter(weapon => weapon.category === 'pistols').map(weapon => weapon.id) },
    restrictedWeapons: ['g3sg1'],
  }
}
