import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

const permissionColumns = [
  [
    { key: 'tournaments', permissions: [
      ['tournaments.view', 'viewTournaments'], ['tournaments.create', 'createTournaments'],
      ['tournaments.participate', 'participateTournaments'], ['tournaments.manage.own', 'manageOwnTournaments'],
      ['tournaments.manage.all', 'manageAllTournaments'],
    ] },
    { key: 'reports', permissions: [['reports.view', 'viewReports']] },
  ],
  [
    { key: 'players', permissions: [['players.view', 'viewPlayers'], ['users.manage', 'manageUsers']] },
    { key: 'administration', permissions: [
      ['roles.manage', 'manageRoles'], ['telegram.manage', 'manageTelegram'], ['pulse.manage', 'managePulse'],
      ['audit.view', 'viewLogs'], ['agents.manage', 'manageAgents'],
    ] },
  ],
] as const

type Permission = (typeof permissionColumns)[number][number]['permissions'][number]

export function RolePermissionGroups({ disabled, renderPermission }: {
  disabled?: boolean
  renderPermission: (permission: Permission) => ReactNode
}) {
  const { t } = useTranslation()

  return (
    <div className="grid items-start gap-3 sm:grid-cols-2">
      {permissionColumns.map(column => (
        <div key={column[0].key} className="grid min-w-0 items-start gap-3 xl:grid-cols-2">
          {column.map(group => (
            <fieldset key={group.key} disabled={disabled} className="min-w-0 rounded-xl border p-3">
              <legend className="px-2 text-sm font-medium text-primary">{t(`adminSettings.${group.key}`)}</legend>
              {group.permissions.map(renderPermission)}
            </fieldset>
          ))}
        </div>
      ))}
    </div>
  )
}
