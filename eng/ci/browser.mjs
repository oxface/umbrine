import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const { id, smokeOnly } = JSON.parse(readFileSync('.artifacts/ci/plan.json', 'utf8'));
const { CI_PROJECT, CI_SHARD, CI_TEST_LIST } = process.env;
if (!id || !CI_PROJECT || !CI_SHARD || !CI_TEST_LIST)
  throw new Error('The selected browser batch must provide a plan, project, shard and test list.');

const minutes = smokeOnly ? 15 : 32;
const deadline = Date.now() + minutes * 60_000;
// Leave the hosted runner time to upload diagnostics even if Aspire or the browser hangs.
const result = spawnSync(
  'timeout',
  [
    '--verbose',
    '--kill-after=30s',
    `${minutes}m`,
    'pnpm',
    'exec',
    'nx',
    'run',
    `${CI_PROJECT}:batch`,
    '--excludeTaskDependencies',
    '--outputStyle=stream',
    '--',
    '--environment',
    `Playwright__TestList=${CI_TEST_LIST}`,
    '--environment',
    `Playwright__Shard=${CI_SHARD}`,
    '--environment',
    `Playwright__PlanId=${id}`,
    '--environment',
    `Playwright__DeadlineUnixMs=${deadline}`,
  ],
  { stdio: 'inherit' },
);
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
