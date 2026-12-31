import { build } from 'esbuild';
import { spawnSync } from 'node:child_process';
import { mkdir } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

// Client suites use the existing Node runner; no browser or additional test framework.
await mkdir(new URL('./.generated/', import.meta.url), { recursive: true });
await build({
  entryPoints: [
    'auth',
    'mosques',
    'administration',
    'dictionaries',
    'teachers',
    'students',
    'ready-features',
    'attendance',
    'examinations',
    'library',
    'reports',
    'audit',
  ].map((name) => fileURLToPath(new URL(`./${name}.spec.ts`, import.meta.url))),
  outdir: fileURLToPath(new URL('./.generated/', import.meta.url)),
  outExtension: { '.js': '.mjs' },
  bundle: true,
  platform: 'node',
  format: 'esm',
  packages: 'external',
  tsconfig: 'tsconfig.json',
});
const result = spawnSync(
  process.execPath,
  [
    '--test',
    ...[
      'auth',
      'mosques',
      'administration',
      'dictionaries',
      'teachers',
      'students',
      'ready-features',
      'attendance',
      'examinations',
      'library',
      'reports',
      'audit',
    ].map((name) => fileURLToPath(new URL(`./.generated/${name}.spec.mjs`, import.meta.url))),
  ],
  { stdio: 'inherit' },
);
process.exitCode = result.status ?? 1;
