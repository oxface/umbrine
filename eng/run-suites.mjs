import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { cpSync, existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { integrationFilters } from './integration-shards.mjs';

const [command, ...options] = process.argv.slice(2);
const suite = command === 'k6-with-cleanup' ? 'k6' : command;
const root = resolve(import.meta.dirname, '..');
const nx = () => fileURLToPath(import.meta.resolve('nx'));
const backend = [
  'Umbrine.Inference.Tests',
  'Umbrine.TimeReporting.Tests',
  'Umbrine.IntegrationTests',
  'Umbrine.Architecture.Tests',
  'Umbrine.AppHost.Tests',
  'Umbrine.HostedEvals.Tests',
];
let built = options.includes('--no-build');
const forwarded = options.filter((arg) => arg !== '--no-build' && arg !== '--no-restore');
const configurationIndex = forwarded.indexOf('--configuration');
const configuration =
  configurationIndex === -1 ? undefined : forwarded.splice(configurationIndex, 2)[1]?.toLowerCase();
const shard = {
  index: Number(process.env.CI_SHARD_INDEX ?? 1),
  total: Number(process.env.CI_SHARD_TOTAL ?? 1),
};
const env = {
  ...process.env,
  UMBRINE_TEST_RUN_ID: process.env.UMBRINE_TEST_RUN_ID ?? randomUUID(),
};
if (!/^[a-zA-Z0-9-]{1,100}$/.test(env.UMBRINE_TEST_RUN_ID))
  throw new Error('UMBRINE_TEST_RUN_ID must use only letters, digits and hyphens.');

const runReports = resolve(root, '.artifacts/test-runs', env.UMBRINE_TEST_RUN_ID);
if (env.CI_REPORTS_DIR)
  process.on('exit', () => {
    // Also after a failed suite, whose reports matter most.
    if (existsSync(runReports))
      cpSync(runReports, resolve(root, env.CI_REPORTS_DIR), { recursive: true });
  });

function run(args, capture = false, input) {
  return execute(process.execPath, args, capture, input);
}

function execute(executable, args, capture = false, input) {
  const result = spawnSync(executable, args, {
    cwd: root,
    env,
    input,
    encoding: 'utf8',
    stdio: capture ? ['pipe', 'pipe', 'inherit'] : 'inherit',
  });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
  return result.stdout;
}

function targets(args, nativeArgs = []) {
  run([
    nx(),
    ...args,
    '--outputStyle=static',
    ...(built ? ['--excludeTaskDependencies'] : []),
    ...(configuration && args.includes('test') ? [`--configuration=${configuration}`] : []),
    ...(nativeArgs.length ? ['--', ...nativeArgs] : []),
  ]);
}

function dotnet(projects, nativeArgs = []) {
  if (projects.length) targets(['run-many', '-t', 'test', '-p', projects.join(',')], nativeArgs);
}

// In CI the test jobs restore the outputs of the build job.
function buildSolution() {
  if (!env.CI && !built) targets(['run', 'repository:build-dotnet']);
  built = true;
}

// Selects every built test project whose name ends in the suffix.
function testCommand(name, suffix, nativeArgs = []) {
  if (configuration && configuration !== 'release')
    throw new Error(`pnpm ${name} runs Release builds only.`);

  return [
    'dotnet',
    'test',
    '--test-modules',
    `**/bin/Release/net11.0/*.${suffix}.dll`,
    '--report-xunit-trx',
    '--results-directory',
    resolve(runReports, name.replace(':', '-')),
    '--results-directory-layout',
    'per-module',
    ...nativeArgs,
    ...forwarded,
  ];
}

// The archive of the build job holds no files outside the repository, so each job that starts an
// AppHost installs the certificate and the Aspire runtime itself.
function prepareHostedRunner(appHost) {
  if (!env.CI) return;

  if (spawnSync('certutil', ['-H']).error) {
    execute('sudo', ['apt-get', 'update']);
    execute('sudo', ['apt-get', 'install', '--yes', 'libnss3-tools']);
  }
  run(['eng/dev-https.mjs', '--trust']);
  execute('dotnet', [
    'msbuild',
    appHost,
    '-target:ResolveAspireCliBundlePaths',
    '-property:Configuration=Release',
    '-getProperty:DcpDir',
    '-m:1',
  ]);
}

function reserveK6Attempt(reports) {
  const id = randomUUID().replaceAll('-', '');
  const k6 = resolve(reports, 'k6');
  const attempt = resolve(k6, id);
  mkdirSync(k6, { recursive: true });
  mkdirSync(attempt);

  const pending = resolve(attempt, 'host-outcome.json.launch.tmp');
  writeFileSync(
    pending,
    JSON.stringify({
      runId: id,
      status: 'incomplete',
      passed: false,
      stage: 'startup',
      startedAt: new Date().toISOString(),
      completedAt: null,
    }),
  );
  renameSync(pending, resolve(attempt, 'host-outcome.json'));
  env.UMBRINE_K6_ATTEMPT_ID = id;
  console.log(`k6 attempt reports in ${attempt}`);
}

switch (suite) {
  case 'fast': {
    const [executable, ...args] = testCommand('test', 'Tests');
    buildSolution();
    execute(executable, args);
    // Options select .NET tests, so the rest of the suite runs only without them.
    if (forwarded.length === 0) {
      targets(['run', 'repository:test-web-unit']);
      targets(['run', 'repository:evals-offline-ci']);
    }
    break;
  }
  case 'integration': {
    const filters = integrationFilters(shard.index, shard.total);
    const command = testCommand('test:integration', 'IntegrationTests', filters);
    buildSolution();
    prepareHostedRunner('orchestration/integration/Umbrine.Integration.AppHost.csproj');
    run(['eng/dev-https.mjs', ...command]);
    break;
  }
  case 'app': {
    if (!(shard.index >= 1 && shard.index <= shard.total))
      throw new Error(`No browser shard ${shard.index} of ${shard.total}.`);

    // HostedBrowserTests passes the shard to Playwright and fails when it runs no journey.
    if (shard.total > 1) env.Playwright__Shard = `${shard.index}/${shard.total}`;
    const command = testCommand('test:app', 'SystemTests', [
      '--explicit',
      'only',
      '--show-live-output',
      'on',
    ]);
    buildSolution();
    prepareHostedRunner('orchestration/e2e/Umbrine.E2E.AppHost.csproj');
    if (env.CI) execute('pnpm', ['test:e2e:install']);
    run(['eng/dev-https.mjs', ...command]);
    break;
  }
  case 'evals-offline-ci':
  case 'evals-hosted':
  case 'evals-offline':
  case 'evals-generate':
  case 'evals-smoke':
  case 'evals-regression':
  case 'evals-compare':
  case 'evals-calibrate':
  case 'evals-calibrate-development':
  case 'evals-calibrate-validation':
    targets(['run', `repository:${suite}`], forwarded);
    break;
  case 'browser':
    targets(['run', 'repository:browser'], forwarded);
    break;
  case 'performance':
  case 'k6':
  case 'bdn': {
    const reports = resolve(root, '.artifacts/test-runs', env.UMBRINE_TEST_RUN_ID, 'performance');
    mkdirSync(reports, { recursive: true });
    if (suite !== 'bdn') reserveK6Attempt(reports);
    console.log(`Performance reports in ${reports}`);

    if (command === 'k6-with-cleanup') run(['eng/aspire-cleanup.mjs']);
    const projects = {
      performance: 'Umbrine.PerformanceTests,Umbrine.Benchmarks',
      k6: 'Umbrine.PerformanceTests',
      bdn: 'Umbrine.Benchmarks',
    };
    targets(['run-many', '-t', 'performance', '-p', projects[suite], '--parallel=1'], forwarded);
    break;
  }
  case 'affected': {
    const { values } = parseArgs({
      args: forwarded,
      options: {
        base: { type: 'string' },
        plan: { type: 'string' },
        'backend-only': { type: 'boolean' },
      },
    });
    const directory = `.artifacts/test-runs/${env.UMBRINE_TEST_RUN_ID}/selection`;
    if (!values.plan)
      run(
        [
          'eng/repository/ci/plan.mjs',
          '--event',
          'workflow_dispatch',
          '--output',
          directory,
          ...(values.base ? ['--base', values.base] : []),
        ],
        true,
      );
    const plan = JSON.parse(
      readFileSync(resolve(root, values.plan ?? `${directory}/plan.json`), 'utf8'),
    );
    if (plan.backend) {
      const fullBackend = plan.fallback || plan.suite !== 'affected';
      const affectedProjects = (target) =>
        plan.paths.length
          ? JSON.parse(
              run(
                [nx(), 'show', 'projects', '--affected', '--stdin', '-t', target, '--json'],
                true,
                plan.paths.join('\n') + '\n',
              ),
            )
          : [];
      if (fullBackend) {
        dotnet(backend);
        targets(['run', 'repository:evals-offline-ci']);
      } else {
        const selected = affectedProjects('test');
        const affected = backend.filter((project) => selected.includes(project));
        dotnet(affected.length ? affected : backend);
        if (affectedProjects('evals-offline-ci').includes('repository'))
          targets(['run', 'repository:evals-offline-ci']);
      }
    }
    if (!values['backend-only']) {
      if (plan.webChecks.length) targets(['run', 'repository:test-web-unit']);
      const runId = env.UMBRINE_TEST_RUN_ID;
      for (const batch of plan.matrix.include) {
        env.UMBRINE_TEST_RUN_ID = `${runId.slice(0, 100 - batch.id.length - 1)}-${batch.id}`;
        targets(
          ['run', `${batch.project}:batch`],
          [
            '--environment',
            `Playwright__TestList=${batch.testList}`,
            '--environment',
            `Playwright__Shard=${batch.shard}`,
            '--environment',
            `Playwright__PlanId=${plan.id}`,
          ],
        );
      }
    }
    break;
  }
  default:
    throw new Error(`Unknown test suite: ${suite}`);
}
