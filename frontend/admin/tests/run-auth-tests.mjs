import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

await mkdir(new URL('./.generated/', import.meta.url), { recursive: true });
await build({
  entryPoints: [fileURLToPath(new URL('./auth.spec.ts', import.meta.url))],
  outfile: fileURLToPath(new URL('./.generated/auth.spec.mjs', import.meta.url)),
  bundle: true,
  platform: 'node',
  format: 'esm',
  packages: 'external',
  tsconfig: 'tsconfig.json',
});
const result = spawnSync(
  process.execPath,
  ['--test', fileURLToPath(new URL('./.generated/auth.spec.mjs', import.meta.url))],
  { stdio: 'inherit' },
);
process.exitCode = result.status ?? 1;
