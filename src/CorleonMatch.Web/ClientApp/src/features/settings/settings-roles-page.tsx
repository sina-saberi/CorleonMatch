import { useState } from 'react'
import { Plus, ShieldCheck, LockKeyhole, Trash2, Check, UsersRound } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useQueryClient } from '@tanstack/react-query'
import { Card, CardHeader, CardTitle, CardContent } from '@/components/ui/card'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { formatNumber } from '@/lib/number-format'
import { resolveLanguage } from '@/localization/i18n'
import type { RoleSettingsItem, RoleSettingsRequest } from '@/api/generated/models'
import { getGetRoleSettingsQueryKey, useGetRoleSettings, useCreateRoleSettings, useUpdateRoleSettings, useDeleteRoleSettings } from '@/api/generated/roles/roles'

const permissionGroups = [
  { key: 'tournaments', permissions: [
    ['tournaments.view', 'viewTournaments'], ['tournaments.create', 'createTournaments'],
    ['tournaments.participate', 'participateTournaments'], ['tournaments.manage.own', 'manageOwnTournaments'],
    ['tournaments.manage.all', 'manageAllTournaments'],
  ] },
  { key: 'players', permissions: [['players.view', 'viewPlayers'], ['users.manage', 'manageUsers']] },
  { key: 'reports', permissions: [['reports.view', 'viewReports']] },
  { key: 'administration', permissions: [
    ['roles.manage', 'manageRoles'], ['telegram.manage', 'manageTelegram'],
    ['audit.view', 'viewLogs'], ['agents.manage', 'manageAgents'],
  ] },
] as const

function RoleEditor({ role, reserved, onDelete, onSaved }: {
  role: RoleSettingsItem; reserved: string[]; onDelete: () => void; onSaved: (role: RoleSettingsItem) => void
}) {
  const { t } = useTranslation()
  const [draft, setDraft] = useState<RoleSettingsRequest>({ name: role.name, description: role.description, permissions: role.permissions })
  const [saved, setSaved] = useState(false)
  const update = useUpdateRoleSettings({ mutation: { onSuccess: result => { setSaved(true); onSaved(result) } } })
  function edit(patch: Partial<RoleSettingsRequest>) {
    setDraft(value => ({ ...value, ...patch }))
    setSaved(false)
    update.reset()
  }
  return <Card className="min-w-0 border ring-0">
    <CardHeader><CardTitle className="flex items-center gap-2"><ShieldCheck className="size-5 text-primary"/>{role.name}</CardTitle></CardHeader>
    <CardContent><form className="flex flex-col gap-4" onSubmit={event => {
      event.preventDefault()
      if (!role.system) update.mutate({ id: role.id, data: draft })
    }}>
      <div className="grid gap-3 sm:grid-cols-2">
        <div className="flex flex-col gap-2"><Label htmlFor="role-name">{t('adminSettings.roleName')}</Label><Input id="role-name" required maxLength={60} disabled={role.system} value={draft.name} onChange={event => edit({ name: event.target.value })}/></div>
        <div className="flex flex-col gap-2"><Label htmlFor="role-description">{t('adminSettings.roleDescription')}</Label><Input id="role-description" maxLength={200} disabled={role.system} value={draft.description} onChange={event => edit({ description: event.target.value })}/></div>
      </div>
      <h3 className="font-semibold">{t('adminSettings.permissions')}</h3>
      <div className="grid items-start gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {permissionGroups.map(group => <fieldset key={group.key} disabled={role.system || update.isPending} className="min-w-0 rounded-xl border p-3">
          <legend className="px-2 text-sm font-medium text-primary">{t(`adminSettings.${group.key}`)}</legend>
          {group.permissions.map(([id, label]) => <label key={id} className="flex items-center gap-3 rounded-lg px-2 py-1.5 text-sm">
            <input type="checkbox" className="size-4 shrink-0 accent-primary" disabled={reserved.includes(id)} checked={draft.permissions.includes(id)} onChange={() => edit({ permissions: draft.permissions.includes(id) ? draft.permissions.filter(p => p !== id) : [...draft.permissions, id] })}/>
            <span>{t(`adminSettings.${label}`)}</span>{reserved.includes(id) && <LockKeyhole className="size-3 shrink-0 text-muted-foreground" aria-label={t('adminSettings.administratorOnly')}/>}
          </label>)}
        </fieldset>)}
      </div>
      {role.system ? <p className="flex items-center gap-2 text-xs text-muted-foreground"><LockKeyhole className="size-4"/>{t('adminSettings.protectedRole')}</p> :
        <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-3">
          <Button type="button" variant="outline" className="text-destructive" onClick={onDelete} disabled={Number(role.memberCount) > 0 || update.isPending}><Trash2/>{t('adminSettings.deleteRole')}</Button>
          <div className="flex items-center gap-3">
            {Number(role.memberCount) > 0 && <span className="text-xs text-muted-foreground">{t('adminSettings.assignedRole')}</span>}
            {saved && <span role="status" className="text-xs text-emerald-400">{t('adminSettings.saved')}</span>}
            {update.isError && <span role="alert" className="text-xs text-destructive">{t('players.operationFailed')}</span>}
            <Button type="submit" disabled={update.isPending}>{t('adminSettings.save')}</Button>
          </div>
        </div>}
    </form></CardContent>
  </Card>
}

export function SettingsRolesPage() {
  const { t, i18n } = useTranslation()
  const queryClient = useQueryClient()
  const query = useGetRoleSettings()
  const [id, setId] = useState('')
  const [creating, setCreating] = useState(false)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [deleting, setDeleting] = useState<RoleSettingsItem | null>(null)
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: getGetRoleSettingsQueryKey() })
    void queryClient.invalidateQueries({ queryKey: ['/api/settings/audit-logs'] })
  }
  const create = useCreateRoleSettings({ mutation: { onSuccess: result => { setId(result.id); setCreating(false); refresh() } } })
  const remove = useDeleteRoleSettings({ mutation: { onSuccess: () => { setDeleting(null); setId(''); refresh() } } })
  if (query.isPending) return <p role="status">{t('common.loading')}</p>
  if (query.isError) return <p role="alert">{t('common.connectionError')} <Button onClick={() => void query.refetch()}>{t('common.retry')}</Button></p>
  const roles = query.data.roles
  const role = roles.find(r => r.id === id) ?? roles[0]
  return <div className="flex flex-col gap-4">
    <Card className="border ring-0">
      <CardHeader><div className="flex items-center justify-between gap-2"><CardTitle>{t('adminSettings.roleList')}</CardTitle><Button size="icon-sm" aria-label={t('adminSettings.createRole')} onClick={() => { setName(''); setDescription(''); create.reset(); setCreating(true) }}><Plus/></Button></div></CardHeader>
      <CardContent className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4">
        {roles.map(r => <Button key={r.id} variant="outline" onClick={() => setId(r.id)} aria-pressed={role?.id === r.id} className={'h-auto min-h-16 w-full justify-start gap-3 p-3 text-start ' + (role?.id === r.id ? 'border-primary/50 bg-primary/10 text-primary' : '')}>
          <ShieldCheck className="size-5 shrink-0"/>
          <span className="flex min-w-0 flex-1 flex-col items-start gap-1">
            <span className="max-w-full truncate font-medium">{r.name}</span>
            <span className="text-xs font-normal text-muted-foreground">{t(r.system ? 'adminSettings.systemRole' : 'adminSettings.customRole')}</span>
            <span className="flex items-center gap-1 text-xs font-normal text-muted-foreground"><UsersRound className="size-3"/>{t('adminSettings.memberCount', { countText: formatNumber(Number(r.memberCount), resolveLanguage(i18n.resolvedLanguage)) })}</span>
          </span>{role?.id === r.id && <Check className="size-4 shrink-0"/>}
        </Button>)}
      </CardContent>
    </Card>
    {role && <RoleEditor key={role.id} role={role} reserved={query.data.administratorOnlyPermissions} onDelete={() => { remove.reset(); setDeleting(role) }} onSaved={() => refresh()}/>}
    <Dialog open={creating} onOpenChange={setCreating}><DialogContent className="dark" dir={i18n.dir()}>
      <DialogHeader><DialogTitle>{t('adminSettings.createRole')}</DialogTitle></DialogHeader>
      <form className="flex flex-col gap-3" onSubmit={event => { event.preventDefault(); create.mutate({ data: { name, description, permissions: [] } }) }}>
        <Label htmlFor="new-role">{t('adminSettings.roleName')}</Label><Input id="new-role" required maxLength={60} value={name} onChange={event => setName(event.target.value)}/>
        <Label htmlFor="new-description">{t('adminSettings.roleDescription')}</Label><Input id="new-description" maxLength={200} value={description} onChange={event => setDescription(event.target.value)}/>
        {create.isError && <p role="alert" className="text-xs text-destructive">{t('players.operationFailed')}</p>}
        <DialogFooter><Button type="button" variant="outline" onClick={() => setCreating(false)}>{t('adminSettings.cancel')}</Button><Button type="submit" disabled={create.isPending}>{t('adminSettings.createRole')}</Button></DialogFooter>
      </form>
    </DialogContent></Dialog>
    <Dialog open={!!deleting} onOpenChange={value => { if (!value) setDeleting(null) }}><DialogContent className="dark" dir={i18n.dir()}>
      <DialogHeader><DialogTitle>{t('adminSettings.deleteRole')}</DialogTitle><DialogDescription>{t('adminSettings.deleteConfirm', { name: deleting?.name ?? '' })}</DialogDescription></DialogHeader>
      {remove.isError && <p role="alert" className="text-xs text-destructive">{t('players.operationFailed')}</p>}
      <DialogFooter><Button variant="outline" onClick={() => setDeleting(null)}>{t('adminSettings.cancel')}</Button><Button variant="destructive" disabled={remove.isPending} onClick={() => { if (deleting) remove.mutate({ id: deleting.id }) }}>{t('adminSettings.deleteRole')}</Button></DialogFooter>
    </DialogContent></Dialog>
  </div>
}
