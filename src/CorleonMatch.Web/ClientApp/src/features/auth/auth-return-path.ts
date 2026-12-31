export function authReturnPath(value: string | null | undefined): string {
  if (!value?.startsWith('/') || value.startsWith('//') || value.includes('\\') || [...value].some(character => character.charCodeAt(0) < 32 || character.charCodeAt(0) === 127)) return '/'
  try {
    const target = new URL(value, 'https://local.invalid')
    const path = decodeURIComponent(target.pathname).replace(/\/+$/, '')
    if (target.origin !== 'https://local.invalid' || path === '/login' || path === '/change-password') return '/'
    return target.pathname + target.search + target.hash
  } catch { return '/' }
}
