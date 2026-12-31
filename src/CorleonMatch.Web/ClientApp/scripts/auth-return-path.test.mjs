import test from 'node:test'
import assert from 'node:assert/strict'
import { authReturnPath } from '../src/features/auth/auth-return-path.ts'

test('Telegram connection target survives login and password-change query encoding', () => {
  const target = '/players/me/settings?section=connected&connectTelegram=1'
  const login = new URLSearchParams({ returnTo: authReturnPath(target) })
  const changePassword = new URLSearchParams({ returnTo: authReturnPath(login.get('returnTo')) })
  assert.equal(authReturnPath(changePassword.get('returnTo')), target)
})

test('return paths stay local and cannot loop through auth routes', () => {
  for (const value of [null, '', 'https://example.com', '//example.com', '/\\example.com', '/\nexample.com', '/login', '/login/', '/%6cogin', '/x/../login', '/change-password?returnTo=/login', '/%']) {
    assert.equal(authReturnPath(value), '/', String(value))
  }
})

test('tournament and demo deep links keep their parameters', () => {
  for (const value of ['/tournaments/123/statistics', '/demo-player?tournamentId=123&mapId=456', '/?pulse=789']) {
    assert.equal(authReturnPath(value), value)
  }
})
