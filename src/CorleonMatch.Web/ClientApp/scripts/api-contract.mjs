import { spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, writeFileSync, readdirSync, rmSync, existsSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const client = fileURLToPath(new URL('../', import.meta.url))
const spec = join(client, 'openapi.json')
const generated = join(client, 'src/api/generated')
const check = process.argv.includes('--check')
const temporary = mkdtempSync(join(tmpdir(), 'corleonmatch-contract-'))
const normalize = text => text.replace(/\r\n/g, '\n')
function snapshot(directory, root = directory) {
  const result = new Map()
  if (!existsSync(directory)) return result
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name)
    if (entry.isDirectory()) {
      for (const [key, value] of snapshot(path, root)) result.set(key, value)
    } else {
      result.set(path.slice(root.length + 1), readFileSync(path, 'utf8'))
    }
  }
  return result
}
function run(command, args) {
  const result = spawnSync(command, args, { cwd: client, stdio: 'inherit' })
  if (result.error) throw result.error
  if (result.status !== 0) throw new Error(command + ' failed: ' + result.status)
}
const previousSpec = existsSync(spec) ? readFileSync(spec, 'utf8') : undefined
const previousGenerated = snapshot(generated)
try {
  const output = join(temporary, 'openapi.json')
  // Keep the offline exporter separate from binaries locked by a live Visual Studio debug session.
  run('dotnet', ['run', '--project', resolve(client, '..', 'CorleonMatch.Web.csproj'), '--no-launch-profile', '--configuration', process.env.CORLEONMATCH_CONTRACT_CONFIGURATION ?? 'ContractGeneration', '--', '--export-openapi', output])
  const latest = JSON.stringify(JSON.parse(readFileSync(output, 'utf8')), null, 2) + '\n'
  writeFileSync(spec, latest)
  run(process.execPath, [join(client, 'node_modules/orval/dist/bin/orval.mjs'), '--config', 'orval.config.ts'])
  if (check) {
    const current = snapshot(generated)
    const sameSpec = previousSpec !== undefined && JSON.stringify(JSON.parse(previousSpec)) === JSON.stringify(JSON.parse(latest))
    const sameGenerated = current.size === previousGenerated.size && [...current].every(([key, value]) =>
      previousGenerated.has(key) && normalize(previousGenerated.get(key)) === normalize(value))
    if (!sameSpec || !sameGenerated) {
      console.error('API contract drift detected. Run npm run api:generate and review the changes.')
      process.exitCode = 1
    } else console.log('API contract and generated client are current.')
  }
} finally {
  if (check) {
    if (previousSpec === undefined) rmSync(spec, { force: true })
    else writeFileSync(spec, previousSpec)
    rmSync(generated, { recursive: true, force: true })
    const { mkdirSync } = await import('node:fs')
    const { dirname } = await import('node:path')
    for (const [key, value] of previousGenerated) {
      const file = join(generated, key)
      mkdirSync(dirname(file), { recursive: true })
      writeFileSync(file, value)
    }
  }
  rmSync(temporary, { recursive: true, force: true })
}
