// Usage: node tests/tools/import-rn-bridge-samples.js <out-dir> <file.ts>...
// See tests/shared/Fixtures/bridge/README.md for the exact refresh command.
// Evaluates the RN bridge-sample modules (plain object literals with type annotations)
// and writes one JSON file per module, keyed by the exported constant name.
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const [outDir, ...files] = process.argv.slice(2);
fs.mkdirSync(outDir, { recursive: true });
for (const file of files) {
  let src = fs.readFileSync(file, 'utf8');
  if (/^export \* from/m.test(src)) continue; // barrel
  // common.ts holds RN's own camelCase model objects, not wire JSON: nothing for the bridge.
  if (path.basename(file) === 'common.ts') continue;
  src = src.replace(/^import[\s\S]*?;\s*$/gm, '');
  const names = [];
  src = src.replace(/export const (\w+)\s*(:[^=]+)?=/g, (_, n) => { names.push(n); return `const ${n} =`; });
  src = src.replace(/^const (\w+)\s*:[^=]+=/gm, 'const $1 =');
  src = src.replace(/ as const\b/g, '');
  if (!names.length) continue;
  const sandbox = { out: null };
  vm.runInNewContext(src + `\nout = {${names.join(',')}};`, sandbox, { filename: file });
  const name = path.basename(file).replace(/\.ts$/, '');
  fs.writeFileSync(path.join(outDir, name + '.json'), JSON.stringify(sandbox.out, null, 2) + '\n');
  console.log(name, names.length);
}
