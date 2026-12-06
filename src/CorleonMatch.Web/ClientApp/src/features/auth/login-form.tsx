import { useTranslation } from 'react-i18next'
import { useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { LabeledInput } from '@/components/molecules/labeled-input'

type LoginFormProps = {
  onSubmit: (username: string, password: string) => Promise<void>
  pending: boolean
  error: string
}

export function LoginForm({ onSubmit, pending, error }: LoginFormProps) {
  const { t } = useTranslation()
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!pending) await onSubmit(username, password)
  }

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle>{t('auth.signIn')}</CardTitle>
        <CardDescription>{t('auth.description')}</CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={submit} className="flex flex-col gap-4">
          <LabeledInput id="username" label={t('auth.username')} dir="ltr" name="username"
            autoComplete="username" value={username}
            onChange={(event) => setUsername(event.target.value)}
            required disabled={pending} />
          <LabeledInput id="password" label={t('auth.password')} dir="ltr" name="password"
            type="password" autoComplete="current-password" value={password}
            onChange={(event) => setPassword(event.target.value)}
            required disabled={pending} />
          {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
          <Button type="submit" disabled={pending}>{pending ? t('auth.signingIn') : t('auth.signIn')}</Button>
        </form>
      </CardContent>
    </Card>
  )
}
