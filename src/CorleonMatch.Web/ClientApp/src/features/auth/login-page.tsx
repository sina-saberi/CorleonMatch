import { useTranslation } from 'react-i18next'
import { LanguageSwitcher } from '@/components/molecules/language-switcher'
import { useState } from 'react'
import { ApiError } from '@/lib/api'
import { useSignIn } from './auth-queries'
import { LoginForm } from './login-form'

export function LoginPage() {
  const { mutateAsync: login, reset, isPending } = useSignIn()
  const { t } = useTranslation()
  const [error, setError] = useState<'auth.invalidCredentials' | 'auth.signInError' | ''>('')

  async function signIn(username: string, password: string) {
    setError('')
    try {
      await login({ data: { userName: username, password } })
    } catch (cause) {
      setError(cause instanceof ApiError && cause.status === 401
        ? 'auth.invalidCredentials'
        : 'auth.signInError')
    } finally {
      reset()
    }
  }

  return (
    <main className="flex min-h-svh flex-col items-center justify-center gap-3 p-4">
      <div className="flex w-full max-w-sm justify-end"><LanguageSwitcher /></div>
      <LoginForm onSubmit={signIn} pending={isPending} error={error ? t(error) : ''} />
    </main>
  )
}
