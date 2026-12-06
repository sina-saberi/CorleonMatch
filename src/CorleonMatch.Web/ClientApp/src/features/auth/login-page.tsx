import { useState } from 'react'
import { ApiError } from '@/lib/api'
import { useSignIn } from './auth-queries'
import { LoginForm } from './components/organisms/login-form'

export function LoginPage() {
  const { mutateAsync: login, reset, isPending } = useSignIn()
  const [error, setError] = useState('')

  async function signIn(username: string, password: string) {
    setError('')
    try {
      await login({ data: { userName: username, password } })
    } catch (cause) {
      setError(cause instanceof ApiError && cause.status === 401
        ? 'Invalid username or password.'
        : 'Unable to sign in. Please try again.')
    } finally {
      reset()
    }
  }

  return (
    <main className="flex min-h-svh items-center justify-center p-4">
      <LoginForm onSubmit={signIn} pending={isPending} error={error} />
    </main>
  )
}
