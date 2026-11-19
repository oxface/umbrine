import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { resolve } from 'node:path';

const id = process.env.UMBRINE_TEST_RUN_ID ?? randomUUID();
if (!/^[a-zA-Z0-9-]{1,100}$/.test(id))
  throw new Error('UMBRINE_TEST_RUN_ID must use only letters, digits and hyphens.');
const artifacts = resolve('.artifacts/test-runs', id, 'performance/bdn');
const args = process.argv.slice(2);
const result = spawnSync(
  'dotnet',
  [
    'run',
    '--project',
    'benchmarks/Umbrine.Benchmarks',
    '--configuration',
    'Release',
    '--no-build',
    '--no-launch-profile',
    '--',
    '--artifacts',
    artifacts,
    ...(args.length ? args : ['--filter', '*']),
  ],
  { stdio: 'inherit' },
);
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
