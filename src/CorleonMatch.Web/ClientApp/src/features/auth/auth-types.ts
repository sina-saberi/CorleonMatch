export type AuthenticatedUser = {
  id: string
  name: string
  roles: string[]
}

export type Session =
  | { status: 'loading' }
  | { status: 'anonymous' }
  | { status: 'authenticated'; user: AuthenticatedUser }
  | { status: 'error' }
