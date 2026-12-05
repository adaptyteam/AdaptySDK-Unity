// Usage: node tests/tools/import-rn-bridge-samples.js <out-dir> <file.ts>...
// See tests/shared/Fixtures/bridge/README.md for the exact refresh command.
//
// Evaluates the RN bridge-sample modules (plain object literals with type annotations) and writes
// one JSON file per module, keyed by the exported constant name. <out-dir> ends up holding exactly
// the modules given: a .json left from a module RN has since removed is deleted.
//
// It fails rather than write a partial file: every `export const` in a module must come out as a
// key, so a construct the stripping below does not understand cannot drop a sample silently.
const fs = require('fs');
const path = require('path');
const vm = require('vm');

const [outDir, ...files] = process.argv.slice(2);
if (!outDir || files.length === 0) {
  console.error('usage: node import-rn-bridge-samples.js <out-dir> <file.ts>...');
  process.exit(2);
}

// common.ts holds RN's own camelCase model objects, not wire JSON: nothing for the bridge.
const SKIPPED = new Set(['common.ts']);

// One import or re-export statement, with or without its semicolon: everything up to the module
// specifier that closes it. A side-effect import (`import './x'`) has a specifier and nothing else.
const IMPORT = /^import\s+(?:[\s\S]*?\s+from\s+)?['"][^'"\n]+['"][ \t]*;?[ \t]*$/gm;
const RE_EXPORT = /^export\s+(?:type\s+)?(?:\*(?:\s+as\s+\w+)?|\{[\s\S]*?\})\s+from\s+['"][^'"\n]+['"][ \t]*;?[ \t]*$/gm;

function convert(file) {
  const original = fs.readFileSync(file, 'utf8');
  const declared = [...original.matchAll(/^export const (\w+)/gm)].map((m) => m[1]);

  let src = original.replace(IMPORT, '').replace(RE_EXPORT, '');
  const names = [];
  src = src.replace(/^export const (\w+)\s*(:[^=]+)?=/gm, (_, n) => {
    names.push(n);
    return `const ${n} =`;
  });
  src = src.replace(/^const (\w+)\s*:[^=]+=/gm, 'const $1 =');
  src = src.replace(/ as const\b/g, '');

  const lost = declared.filter((n) => !names.includes(n));
  if (lost.length) {
    throw new Error(`${file}: lost ${lost.join(', ')} while stripping TypeScript`);
  }
  if (!names.length) {
    return null; // a barrel, or a module of types only
  }

  const sandbox = { out: null };
  vm.runInNewContext(src + `\nout = {${names.join(',')}};`, sandbox, { filename: file });
  const missing = names.filter((n) => sandbox.out[n] === undefined);
  if (missing.length) {
    throw new Error(`${file}: ${missing.join(', ')} evaluated to undefined`);
  }
  return sandbox.out;
}

fs.mkdirSync(outDir, { recursive: true });
const written = new Set();
for (const file of files) {
  if (SKIPPED.has(path.basename(file))) continue;
  const samples = convert(file);
  if (!samples) continue;
  const name = path.basename(file).replace(/\.ts$/, '') + '.json';
  fs.writeFileSync(path.join(outDir, name), JSON.stringify(samples, null, 2) + '\n');
  written.add(name);
  console.log(name, Object.keys(samples).length);
}

for (const stale of fs.readdirSync(outDir)) {
  if (stale.endsWith('.json') && !written.has(stale)) {
    fs.unlinkSync(path.join(outDir, stale));
    console.log(stale, 'removed');
  }
}
