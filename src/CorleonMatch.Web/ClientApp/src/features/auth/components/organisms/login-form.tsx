import { useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Alert, AlertDescription } from '@/components/ui/alert'
import { LabeledInput } from '@/components/shared/molecules/labeled-input'

type LoginFormProps = {
  onSubmit: (username: string, password: string) => Promise<void>
  pending: boolean
  error: string
}

export function LoginForm({ onSubmit, pending, error }: LoginFormProps) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!pending) await onSubmit(username, password)
  }

  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle>Sign in</CardTitle>
        <CardDescription>Sign in to CorleonMatch.</CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={submit} className="flex flex-col gap-4">
          <LabeledInput id="username" label="Username" name="username"
            autoComplete="username" value={username}
            onChange={(event) => setUsername(event.target.value)}
            required disabled={pending} />
          <LabeledInput id="password" label="Password" name="password"
            type="password" autoComplete="current-password" value={password}
            onChange={(event) => setPassword(event.target.value)}
            required disabled={pending} />
          {error && <Alert variant="destructive"><AlertDescription>{error}</AlertDescription></Alert>}
          <Button type="submit" disabled={pending}>{pending ? 'Signing in…' : 'Sign in'}</Button>
        </form>
      </CardContent>
    </Card>
  )
}
