import { useState, type FormEvent } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { getGetCurrentUserQueryKey, useChangeTemporaryPassword } from '@/api/generated/authentication/authentication'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { LanguageSwitcher } from '@/components/molecules/language-switcher'
import { LabeledInput } from '@/components/molecules/labeled-input'
import { useSignOut } from './auth-queries'

export function ChangeTemporaryPasswordPage() {
  const { t } = useTranslation()
  const client = useQueryClient()
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [error, setError] = useState('')
  const change = useChangeTemporaryPassword({ mutation: { gcTime: 0, retry: false } })
  const logout = useSignOut()
  const pending = change.isPending || logout.isPending

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pending) return
    setError('')
    if (newPassword !== confirmation) { setError(t('auth.passwordMismatch')); return }
    if (newPassword === currentPassword) { setError(t('auth.passwordUnchanged')); return }
    if (newPassword.length < 6 || !/[a-z]/.test(newPassword) || !/[0-9]/.test(newPassword)) {
      setError(t('auth.passwordRequirements')); return
    }
    try {
      await change.mutateAsync({ data: { currentPassword, newPassword } })
      setCurrentPassword('')
      setNewPassword('')
      setConfirmation('')
      await client.invalidateQueries({ queryKey: getGetCurrentUserQueryKey() })
    } catch { setError(t('auth.changePasswordError')) }
    finally { change.reset() }
  }

  return <main className="flex min-h-svh flex-col items-center justify-center gap-3 p-4">
    <div className="flex w-full max-w-sm justify-end"><LanguageSwitcher /></div>
    <Card className="w-full max-w-sm">
      <CardHeader><CardTitle>{t('auth.changePassword')}</CardTitle><CardDescription>{t('auth.changePasswordDescription')}</CardDescription></CardHeader>
      <CardContent>
        <form className="flex flex-col gap-4" onSubmit={submit}>
          <LabeledInput id="temporary-password" label={t('auth.temporaryPassword')} dir="ltr" type="password" autoComplete="current-password" value={currentPassword} onChange={event => setCurrentPassword(event.target.value)} required maxLength={256} disabled={pending} />
          <LabeledInput id="new-password" label={t('auth.newPassword')} dir="ltr" type="password" autoComplete="new-password" value={newPassword} onChange={event => setNewPassword(event.target.value)} required maxLength={256} disabled={pending} />
          <p className="text-xs text-muted-foreground">{t('auth.passwordRequirements')}</p>
          <LabeledInput id="confirm-password" label={t('auth.confirmPassword')} dir="ltr" type="password" autoComplete="new-password" value={confirmation} onChange={event => setConfirmation(event.target.value)} required maxLength={256} disabled={pending} />
          {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
          <Button type="submit" disabled={pending}>{t('auth.changePassword')}</Button>
          <Button type="button" variant="outline" disabled={pending} onClick={() => logout.mutate()}>{t('header.signOut')}</Button>
        </form>
      </CardContent>
    </Card>
  </main>
}
