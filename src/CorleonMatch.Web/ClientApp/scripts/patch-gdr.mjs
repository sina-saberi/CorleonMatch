// Narrow hooks for GDR 0.2.0's skipped temporary entities and effect names.
// Keep its packet framing, send-table decoders and replay parser unchanged.
import { readFile, writeFile } from 'node:fs/promises'

const file = new URL('../node_modules/@gdrjs/source1/dist/legacy.js', import.meta.url)
const before = `      case 26: {
        r.skip(8);
        r.skip(this.netProto >= 24 ? r.readVarU32() : r.readBits(17));
        return true;
      }`
const after = `      case 26: {
        const count = r.readBits(8);
        const data = r.sub(this.netProto >= 24 ? r.readVarU32() : r.readBits(17));
        p.game?.tempEntities?.(p, data, count);
        return true;
      }`
const source = await readFile(file, 'utf8')
if (source.includes(after)) console.log('GDR temporary-entity hook already applied.')
else {
  if (!source.includes(before)) throw new Error('GDR legacy parser changed; review the temporary-entity hook before installing.')
  await writeFile(file, source.replace(before, after))
  console.log('Applied GDR temporary-entity hook.')
}

const parserFile = new URL('../node_modules/@gdrjs/source1/dist/parser.js', import.meta.url)
const entryBefore = '  tableEntry(table, idx, key, data) {'
const entryAfter = `${entryBefore}\n    this.game?.stringTableEntry?.(this, table, idx, key);`
const parserSource = await readFile(parserFile, 'utf8')
if (parserSource.includes(entryAfter)) console.log('GDR string-table hook already applied.')
else {
  if (!parserSource.includes(entryBefore)) throw new Error('GDR parser changed; review the string-table hook before installing.')
  await writeFile(parserFile, parserSource.replace(entryBefore, entryAfter))
  console.log('Applied GDR string-table hook.')
}
