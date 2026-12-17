// TODO(BACKEND_REPORT): player profile/career panels have no sample data; accepted career statistics and profile administration endpoints are not bound here. Live bot match statistics are shown in the tournament statistics tab.
import { useState, type ReactNode, type FormEvent } from 'react'
import { Navigate, useNavigate, useLocation, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { UserRound, Gamepad2, Send, Shield, KeyRound, Ban, Trash2, type LucideIcon } from 'lucide-react'
import { Accordion, AccordionItem, AccordionTrigger, AccordionContent } from '@/components/ui/accordion'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Select, SelectTrigger, SelectValue, SelectContent, SelectItem, SelectGroup } from '@/components/ui/select'
import { Label } from '@/components/ui/label'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { PlayerAvatar } from '@/components/atoms/player-avatar'
import { usePlayerProfile, type PlayerProfileContext } from './player-profile-context'
import { usePlayerPreviewStore, temporaryPassword, type AccountInput } from './player-preview-store'

type Section = 'personal' | 'connected' | 'role'
type Status = 'saved' | 'invalid'

function SettingsSection({ value, title, icon: Icon, children }: { value: string; title: string; icon: LucideIcon; children: ReactNode }) {
    return <AccordionItem value={value} className="w-full rounded-xl border bg-card not-last:border-b">
        <AccordionTrigger className="items-center gap-3 px-4 py-4 text-start hover:bg-muted/30 hover:no-underline data-[state=open]:rounded-b-none">
            <Icon className="size-5 shrink-0 text-primary" /><span className="flex-1">{title}</span>
        </AccordionTrigger>
        <AccordionContent className="border-t px-4 pt-5 pb-6 sm:px-6 sm:pt-6">
            <div className="mx-auto w-full max-w-xl">{children}</div>
        </AccordionContent>
    </AccordionItem>
}

function SettingsForm({ player, self, administrator, initialSection }: PlayerProfileContext & { initialSection: string }) {
    const { t, i18n } = useTranslation()
    const navigate = useNavigate()
    const players = usePlayerPreviewStore(s => s.players)
    const edit = usePlayerPreviewStore(s => s.edit)
    const ensure = usePlayerPreviewStore(s => s.ensure)
    const remove = usePlayerPreviewStore(s => s.remove)
    const toggleDisabled = usePlayerPreviewStore(s => s.toggleDisabled)
    const [input, setInput] = useState<AccountInput>({ name: player.name, username: player.username, email: player.email, role: player.role, avatar: player.avatar, gameIdentity: player.gameIdentity ?? '', telegram: player.telegram ?? '' })
    const [statuses, setStatuses] = useState<Partial<Record<Section, Status>>>({})
    const [action, setAction] = useState<'reset' | 'disable' | 'delete' | null>(null)
    const [password, setPassword] = useState('')
    const close = () => { setAction(null); setPassword('') }
    const update = (key: keyof AccountInput, value: string, section: Section) => { setInput(v => ({ ...v, [key]: value })); setStatuses(v => ({ ...v, [section]: undefined })) }
    const submit = (section: Section) => (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault()
        if (!self && !administrator) return
        let values: Partial<AccountInput>
        if (section === 'personal') {
            const name = input.name.trim(), username = administrator ? input.username.trim() : player.username
            if (!name || !username || players.some(p => p.id !== player.id && p.username.toLowerCase() === username.toLowerCase())) {
                setStatuses(v => ({ ...v, personal: 'invalid' })); return
            }
            values = { name, username, email: input.email.trim(), avatar: input.avatar }
        } else if (section === 'connected') {
            values = { gameIdentity: input.gameIdentity?.trim(), telegram: input.telegram?.trim() }
        } else {
            if (!administrator || self) return
            values = { role: input.role }
        }
        ensure(player)
        edit(player.id, values)
        setStatuses(v => ({ ...v, [section]: 'saved' }))
    }
    const field = (key: 'name' | 'username' | 'email' | 'gameIdentity' | 'telegram', section: Section, disabled = false) => <div className="flex flex-col gap-2"><Label htmlFor={key}>{t(key === 'gameIdentity' || key === 'telegram' ? `profile.${key}` : `players.${key}`)}</Label><Input id={key} value={input[key] ?? ''} disabled={disabled} type={key === 'email' ? 'email' : 'text'} maxLength={key === 'email' ? 254 : 100} required={key === 'name' || key === 'username'} onChange={e => update(key, e.target.value, section)} /></div>
    const footer = (section: Section) => <div className="flex flex-wrap items-center justify-end gap-3">{statuses[section] && <p role="status" className={statuses[section] === 'invalid' ? 'me-auto text-sm text-destructive' : 'me-auto text-sm text-emerald-400'}>{t(statuses[section] === 'invalid' ? 'players.invalid' : 'profile.saved')}</p>}<Button type="submit">{t('players.save')}</Button></div>
    return <>
        <Accordion type="multiple" defaultValue={[initialSection]} className="gap-3" dir={i18n.dir()}>
            <SettingsSection value="personal" title={t('profile.personal')} icon={UserRound}>
                <form className="flex flex-col gap-4" onSubmit={submit('personal')}>
                    <div className="flex flex-wrap items-center gap-3"><PlayerAvatar name={input.name} src={input.avatar} className="size-16 text-xl" /><div className="min-w-0 flex-1"><Label htmlFor="avatar">{t('profile.avatar')}</Label><Input id="avatar" type="file" accept="image/png,image/jpeg,image/webp" className="mt-2" onChange={e => { const file = e.target.files?.[0]; if (!file || file.size > 2 * 1024 * 1024 || !['image/png', 'image/jpeg', 'image/webp'].includes(file.type)) return; const reader = new FileReader(); reader.onload = () => { if (typeof reader.result === 'string') update('avatar', reader.result, 'personal') }; reader.readAsDataURL(file) }} /></div>{input.avatar && <Button type="button" variant="outline" size="sm" onClick={() => update('avatar', '', 'personal')}>{t('profile.removeAvatar')}</Button>}</div>
                    {field('name', 'personal')}{field('username', 'personal', !administrator)}{field('email', 'personal')}
                    {footer('personal')}
                </form>
            </SettingsSection>
            <SettingsSection value="connected" title={t('profile.connected')} icon={Gamepad2}>
                <form className="flex flex-col gap-4" onSubmit={submit('connected')}>
                    <div className="flex items-start gap-3"><Gamepad2 className="mt-7 size-5 text-primary" /><div className="min-w-0 flex-1">{field('gameIdentity', 'connected')}</div></div>
                    <div className="flex items-start gap-3"><Send className="mt-7 size-5 text-primary" /><div className="min-w-0 flex-1">{field('telegram', 'connected')}</div></div>
                    {footer('connected')}
                </form>
            </SettingsSection>
            {self && <SettingsSection value="security" title={t('profile.security')} icon={Shield}>
                <form className="flex flex-col gap-4" onSubmit={e => e.preventDefault()}>
                    {(['currentPassword', 'newPassword', 'confirmPassword'] as const).map(key => <div key={key} className="flex flex-col gap-2"><Label htmlFor={key}>{t(`profile.${key}`)}</Label><Input id={key} type="password" autoComplete={key === 'currentPassword' ? 'current-password' : 'new-password'} disabled /></div>)}
                    <Button disabled type="submit" className="self-end">{t('profile.changePassword')}</Button>
                </form>
            </SettingsSection>}
            {administrator && <SettingsSection value="administration" title={t('profile.administration')} icon={Shield}>
                <div className="flex flex-col gap-2">
                    {!self &&
                        <form className="flex flex-col gap-2" onSubmit={submit('role')}>
                            <Label htmlFor="profile-role">{t('players.role')}</Label>
                            <div className="flex w-full items-center gap-2">
                                <Select value={input.role} dir={i18n.dir()} onValueChange={value => update('role', value, 'role')}><SelectTrigger id="profile-role" className="min-w-0 flex-1 border bg-background dark:bg-background"><SelectValue /></SelectTrigger><SelectContent><SelectGroup><SelectItem value="Player">{t('players.regular')}</SelectItem><SelectItem value="Administrator">{t('players.administrator')}</SelectItem></SelectGroup></SelectContent></Select>
                                <Button type="submit">{t('players.save')}</Button>
                            </div>
                            {statuses.role && <p role="status" className="text-sm text-emerald-400">{t('profile.saved')}</p>}
                        </form>
                    }
                    <div className="flex flex-col gap-2"><Button variant="outline" className="justify-start" onClick={() => setAction('reset')}><KeyRound />{t('players.reset')}</Button><Button variant="outline" disabled={self} className="justify-start" onClick={() => setAction('disable')}><Ban />{t(player.disabled ? 'profile.enable' : 'profile.disable')}</Button><Button variant="outline" disabled={self} className="justify-start text-destructive hover:text-destructive" onClick={() => setAction('delete')}><Trash2 />{t('players.delete')}</Button></div>
                </div>
            </SettingsSection>}
        </Accordion>
        <Dialog open={action !== null} onOpenChange={v => { if (!v) close() }}><DialogContent className="dark" dir={i18n.dir()}><DialogHeader><DialogTitle>{t(action === 'delete' ? 'players.delete' : action === 'disable' ? (player.disabled ? 'profile.enable' : 'profile.disable') : 'players.reset')}</DialogTitle><DialogDescription>{t(action === 'delete' ? 'players.deleteConfirm' : action === 'disable' ? 'profile.disableConfirm' : 'players.resetConfirm', { name: player.name })}</DialogDescription></DialogHeader>{password && <><p className="text-xs text-muted-foreground">{t('players.temporaryPreview')}</p><Input readOnly dir="ltr" value={password} onFocus={e => e.target.select()} /></>}<DialogFooter><Button variant="outline" onClick={close}>{t('common.close')}</Button>{!password && <Button disabled={!administrator || (self && action !== 'reset')} variant={action === 'delete' ? 'destructive' : 'default'} onClick={() => { if (!administrator) return; if (action === 'reset') setPassword(temporaryPassword()); else if (!self && action === 'disable') { toggleDisabled(player.id); close() } else if (!self && action === 'delete') { remove(player.id); close(); navigate('/players') } }}>{t(action === 'delete' ? 'players.delete' : action === 'disable' ? (player.disabled ? 'profile.enable' : 'profile.disable') : 'players.reset')}</Button>}</DialogFooter></DialogContent></Dialog>
    </>
}

export function PlayerSettingsPage() {
    const context = usePlayerProfile()
    const location = useLocation()
    const [params] = useSearchParams()
    const initialSection = params.get('section') === 'administration' && context.administrator ? 'administration' : 'personal'
    if (context.player.removed || (!context.self && !context.administrator)) return <Navigate to="../overview" replace />
    return <SettingsForm key={context.player.id + ':' + location.key} {...context} initialSection={initialSection} />
}
