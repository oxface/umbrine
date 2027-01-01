import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const plan = JSON.parse(readFileSync('.artifacts/ci/plan.json', 'utf8'));
if (plan.backendSmoke) {
  const project = 'tests/Umbrine.Architecture.Tests/Umbrine.Architecture.Tests.csproj';
  run('dotnet', ['build', project, '--configuration', 'Debug', '--no-restore', '-m:1']);
  run('dotnet', [
    'test',
    '--project',
    project,
    '--configuration',
    'Debug',
    '--no-build',
    '--no-restore',
  ]);
}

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
if (
  plan.event !== 'workflow_dispatch' &&
  plan.event !== 'schedule' &&
  !plan.backend &&
  !plan.testFiles.length &&
  (commands.length || plan.paths.some((path) => path.startsWith('tests/e2e/')))
)
  commands.push(['check:e2e']);

for (const args of commands) run('pnpm', args);

function run(executable, args) {
  const result = spawnSync(executable, args, { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}
