import { spawnSync } from 'node:child_process';

const [profile, ...args] = process.argv.slice(2);
const env = { ...process.env, UMBRINE_EVAL_PROFILE: profile };
const evaluationArgs = [];
for (let index = 0; index < args.length; index++) {
  const arg = args[index];
  if (arg === '--environment') {
    const setting = args[++index] ?? '';
    const separator = setting.indexOf('=');
    if (!setting.startsWith('Evaluation__') || separator <= 0)
      throw new Error('Expected --environment Evaluation__Setting=value.');
    env[setting.slice(0, separator)] = setting.slice(separator + 1);
  } else {
    evaluationArgs.push(arg);
  }
}
const result = spawnSync(
  'dotnet',
  [
    'run',
    '--project',
    'tests/Umbrine.InferenceEvals',
    '--configuration',
    'Release',
    '--no-build',
    '--no-launch-profile',
    '--',
    ...evaluationArgs,
  ],
  { env, stdio: 'inherit' },
);
if (result.error) throw result.error;
process.exitCode = result.status ?? 1;
