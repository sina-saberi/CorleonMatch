import type { CasualMatchDetail, CreateCasualMatchCommand } from '@/api/generated/models'
import { tournamentDefaults, type TournamentCreateValues } from '@/features/tournaments/tournament-create-schema'
import type { MatchMode } from '@/features/tournaments/tournament-form'
import type { AppLanguage } from '@/localization/i18n'

export function casualMatchFormValues(language: AppLanguage, match?: CasualMatchDetail): TournamentCreateValues {
  const defaults = tournamentDefaults(language)
  const settings = match?.configuration
  return {
    ...defaults, name: match?.name ?? defaults.name, description: match?.description ?? '',
    maps: [match?.map ?? 'de_dust2'], capacity: Number(match?.capacity ?? defaults.capacity),
    friendlyFire: settings?.friendlyFire ?? false, restrictedWeapons: [...match?.restrictedWeapons ?? []],
    deathmatchMinutes: Number(match?.deathmatchMinutes ?? 5),
    randomSpawns: settings?.randomSpawns ?? true, freeForAll: settings?.freeForAll ?? true,
    rounds: Number(settings?.rounds ?? defaults.rounds), switchAfter: Number(settings?.switchAfter ?? defaults.switchAfter),
    roundTime: Number(settings?.roundTime ?? defaults.roundTime), buyTime: Number(settings?.buyTime ?? defaults.buyTime),
    freezeTime: Number(settings?.freezeTime ?? defaults.freezeTime), bombTime: Number(settings?.bombTime ?? defaults.bombTime),
    startMoney: Number(settings?.startMoney ?? defaults.startMoney),
    warmup: { ...defaults.warmup, enabled: false, maps: [] },
  }
}

export function casualMatchSettings(values: TournamentCreateValues, mode: MatchMode): Omit<CreateCasualMatchCommand, 'kind'> {
  const { name, description, maps, capacity, restrictedWeapons, friendlyFire } = values
  return {
    name, description, map: maps[0], capacity, restrictedWeapons, friendlyFire,
    ...(mode === 'deathmatch' ? { deathmatchMinutes: values.deathmatchMinutes, randomSpawns: values.randomSpawns, freeForAll: values.freeForAll } : {
      rounds: values.rounds, switchAfter: values.switchAfter, roundTime: values.roundTime,
      buyTime: values.buyTime, freezeTime: values.freezeTime, bombTime: values.bombTime, startMoney: values.startMoney,
    }),
  }
}
