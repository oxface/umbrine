import { spawnSync } from 'node:child_process';

for (const agent of [
  'hiring-criterion',
  'hiring-opening-blueprint',
  'hiring-candidate-brief',
  'text-formatting',
]) {
  const result = spawnSync(
    process.execPath,
    ['eng/run-eval.mjs', 'offline', `--Evaluation:Agent=${agent}`],
    { stdio: 'inherit' },
  );
  if (result.error) throw result.error;
  if (result.status !== 0) {
    process.exitCode = result.status ?? 1;
    break;
  }
}
