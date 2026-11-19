import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';

const engine = process.env.CONTAINER_ENGINE ?? 'podman';
const name = `umbrine-tests-${randomUUID()}`;
const password = randomUUID();
const testArguments = process.argv.slice(2);
const target =
  testArguments[0] === '--project' ? testArguments.splice(0, 2) : ['--solution', 'Umbrine.slnx'];
function run(command, args, options = {}) {
  const result = spawnSync(command, args, { encoding: 'utf8', ...options });
  if (result.error || result.status !== 0)
    throw new Error(`${command} failed: ${result.stderr ?? ''}`, { cause: result.error });
  return result.stdout?.trim();
}
try {
  run(engine, [
    'run',
    '--detach',
    '--name',
    name,
    '--publish',
    '127.0.0.1::5432',
    '--env',
    `POSTGRES_PASSWORD=${password}`,
    'postgres:18.6',
  ]);
  const deadline = Date.now() + 60_000;
  while (
    spawnSync(engine, ['exec', name, 'pg_isready', '-U', 'postgres'], { stdio: 'ignore' })
      .status !== 0
  ) {
    if (Date.now() > deadline)
      throw new Error('PostgreSQL did not become ready within 60 seconds.');
    await new Promise((resolve) => setTimeout(resolve, 500));
  }
  const port = run(engine, ['port', name, '5432']).split(':').at(-1);
  run('dotnet', ['test', ...target, ...testArguments], {
    stdio: 'inherit',
    env: {
      ...process.env,
      UMBRINE_TEST_POSTGRES: `Host=localhost;Port=${port};Database=postgres;Username=postgres;Password=${password}`,
    },
  });
} finally {
  // PostgreSQL 18 declares an anonymous data volume for this disposable container.
  spawnSync(engine, ['rm', '--force', '--volumes', name], { stdio: 'inherit' });
}
