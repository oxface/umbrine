import { execFile } from 'node:child_process';
import { mkdir, rm, writeFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { promisify } from 'node:util';

const execute = promisify(execFile);
const root = fileURLToPath(new URL('../', import.meta.url));
const profiles = {
  offline: { Live: false, Judge: false, MaxCalls: 1 },
  generate: { Live: true, Judge: false, MaxCalls: 7 },
  smoke: { Live: true, Judge: true, Case: 'sparse-notes', MaxCalls: 4 },
  regression: { Live: true, Judge: true, MaxCalls: 28 },
  compare: {
    Live: true,
    Judge: true,
    Models: 'gpt-6.1-terra,gpt-6.1-sol',
    MaxCalls: 56,
  },
  calibration: { Live: true, Judge: true, Calibration: true, MaxCalls: 8 },
  'calibration-development': {
    Live: true,
    Judge: true,
    Calibration: true,
    CalibrationSplit: 'development',
    MaxCalls: 4,
  },
  'calibration-validation': {
    Live: true,
    Judge: true,
    Calibration: true,
    CalibrationSplit: 'validation',
    MaxCalls: 4,
  },
};
const overrideKeys = new Set([
  'Agent',
  'Case',
  'Models',
  'Repetitions',
  'MaxCalls',
  'MaxOutputTokens',
  'ReasoningEffort',
  'JudgeModel',
  'JudgeMaxOutputTokens',
  'JudgeReasoningEffort',
  'TimeoutSeconds',
]);

async function invokeAspire(args, { repository, timeout, signal }) {
  try {
    const result = await execute(
      'npm',
      ['--silent', '--prefix', 'orchestration/local', 'run', 'aspire', '--', ...args],
      { cwd: repository, timeout, signal, maxBuffer: 8 * 1024 * 1024 },
    );
    return result.stdout;
  } catch (error) {
    // CLI output (especially describe/start) can contain credentials or dashboard tokens.
    throw new Error(`Aspire ${args[0]} failed. Inspect the targeted eval AppHost logs.`, {
      cause: error,
    });
  }
}

export async function runEvaluation(
  [profile, ...overrides],
  { repository = root, invoke = invokeAspire } = {},
) {
  if (!Object.hasOwn(profiles, profile)) throw new Error('Select a documented eval profile.');
  const settings = {
    Agent: 'hiring-criterion',
    Models: '',
    Case: '',
    Calibration: false,
    CalibrationSplit: 'all',
    Repetitions: 1,
    TimeoutSeconds: 900,
    ...profiles[profile],
  };
  for (const argument of overrides) {
    const match = /^--Evaluation:([A-Za-z]+)=(.*)$/.exec(argument);
    if (!match || !overrideKeys.has(match[1]))
      throw new Error('Use --Evaluation:Setting=value; Live/Judge/Calibration follow the profile.');
    settings[match[1]] = match[2];
  }

  const maxCalls = Number(settings.MaxCalls);
  const callTimeout = Number(settings.TimeoutSeconds);
  if (!Number.isInteger(maxCalls) || maxCalls < 1 || maxCalls > 100)
    throw new Error('MaxCalls must be between 1 and 100.');
  if (!Number.isSafeInteger(callTimeout) || callTimeout < 1)
    throw new Error('TimeoutSeconds must be a positive integer.');
  const waitSeconds = Math.min(2_000_000, maxCalls * callTimeout + 120);
  const apphost = resolve(repository, 'orchestration/evals/Umbrine.Evals.AppHost.csproj');
  const lock = resolve(repository, '.artifacts/evals-run.lock');
  await mkdir(resolve(repository, '.artifacts'), { recursive: true });
  try {
    await mkdir(lock);
  } catch (error) {
    throw new Error('Another eval run owns .artifacts/evals-run.lock; inspect its owner first.', {
      cause: error,
    });
  }

  const controller = new AbortController();
  let interrupted = 0;
  const interrupt = (signal) => {
    interrupted = signal === 'SIGINT' ? 130 : 143;
    controller.abort();
  };
  process.on('SIGINT', interrupt);
  process.on('SIGTERM', interrupt);
  const aspire = (args, timeout = 180_000, cleanup = false) =>
    invoke(args, {
      repository,
      timeout,
      signal: cleanup ? undefined : controller.signal,
    });
  const target = ['--apphost', apphost, '--non-interactive'];
  let attempted = false;

  try {
    await writeFile(resolve(lock, 'owner.json'), JSON.stringify({ pid: process.pid, apphost }));
    const sessions = JSON.parse(await aspire(['ps', '--format', 'Json', '--non-interactive']));
    if (sessions.some((session) => resolve(session.appHostPath) === apphost))
      throw new Error('The eval AppHost is already running. Stop it before an automated run.');

    attempted = true;
    await aspire([
      'start',
      ...target,
      '--',
      ...Object.entries(settings).map(([key, value]) => `--Evaluation:${key}=${value}`),
    ]);
    await aspire(['resource', 'inference-evals', 'start', ...target]);
    await aspire(
      ['wait', 'inference-evals', '--status', 'down', '--timeout', String(waitSeconds), ...target],
      (waitSeconds + 30) * 1000,
    );

    const snapshot = JSON.parse(
      await aspire(['describe', 'inference-evals', '--format', 'Json', ...target]),
    );
    const resource = snapshot.resources.find((item) => item.displayName === 'inference-evals');
    if (resource?.state !== 'Finished' || !Number.isInteger(resource.exitCode))
      throw new Error('The evaluator did not finish with an exit code. Inspect its AppHost logs.');

    console.log(`Eval ${profile}: exit ${resource.exitCode}. Reports: .artifacts/evals/`);
    return resource.exitCode === 0 ? 0 : 1;
  } catch (error) {
    if (interrupted) return interrupted;
    throw error;
  } finally {
    try {
      if (attempted) await aspire(['stop', ...target], 180_000, true);
      await rm(lock, { recursive: true, force: true });
    } finally {
      process.off('SIGINT', interrupt);
      process.off('SIGTERM', interrupt);
    }
    // A failed stop leaves the ownership lock in place for explicit recovery.
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    process.exitCode = await runEvaluation(process.argv.slice(2));
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
