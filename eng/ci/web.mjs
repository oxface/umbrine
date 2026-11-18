import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const plan = JSON.parse(readFileSync('.artifacts/ci/plan.json', 'utf8'));
const commands = [];
for (const [command, packages] of [
  ['check', plan.webChecks],
  ['build', plan.webBuilds],
]) {
  if (!packages.length) continue;
  commands.push([
    'exec',
    'nx',
    'run-many',
    `--target=${command}`,
    `--projects=${packages.join(',')}`,
    '--parallel=1',
    '--outputStyle=static',
  ]);
}
if (commands.length) commands.push(['test:web:unit']);

for (const args of commands) {
  const result = spawnSync('pnpm', args, { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}
