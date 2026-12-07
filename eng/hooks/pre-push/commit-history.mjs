import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';

const [remote] = process.argv.slice(2);
const defaultBranch = spawnSync(
  'git',
  ['rev-parse', '--verify', '--quiet', `refs/remotes/${remote}/HEAD^{commit}`],
  { encoding: 'utf8' },
);
if (defaultBranch.error) throw defaultBranch.error;

const emptyOid = /^0+$/;
for (const update of readFileSync(0, 'utf8').trim().split('\n')) {
  const [, tip, destination, previousTip] = update.split(/\s+/);
  if (!destination?.startsWith('refs/heads/') || emptyOid.test(tip)) continue;

  const base = defaultBranch.stdout.trim() || (emptyOid.test(previousTip) ? '' : previousTip);
  if (base === tip) continue;

  const args = ['exec', 'commitlint', ...(base ? ['--from', base] : []), '--to', tip];
  const result = spawnSync('pnpm', args, { stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}
