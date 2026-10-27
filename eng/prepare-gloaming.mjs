import { spawnSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import {
  existsSync,
  mkdirSync,
  readFileSync,
  readdirSync,
  renameSync,
  rmSync,
  writeFileSync,
} from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const lock = JSON.parse(readFileSync(join(root, 'eng/gloaming.json'), 'utf8'));
const feed = join(root, '.artifacts/gloaming-feed');
const hash = (path) => createHash('sha256').update(readFileSync(path)).digest('hex');
const marker = join(feed, 'snapshot.json');
if (existsSync(marker)) {
  const saved = JSON.parse(readFileSync(marker, 'utf8'));
  if (
    saved.revision === lock.revision &&
    saved.version === lock.version &&
    saved.packages.length > 0 &&
    saved.packages.every(
      (p) => existsSync(join(feed, p.file)) && hash(join(feed, p.file)) === p.sha256,
    )
  ) {
    console.log(`Gloaming ${lock.version}: verified local feed is ready.`);
    process.exit(0);
  }
  throw new Error(
    'The existing Gloaming feed differs from eng/gloaming.json. Move .artifacts/gloaming-feed aside before preparing the new snapshot.',
  );
}
const supplied = process.argv.indexOf('--source');
if (supplied >= 0 && !process.argv[supplied + 1])
  throw new Error('--source requires a checkout path.');
const source = resolve(
  root,
  supplied >= 0
    ? process.argv[supplied + 1]
    : (process.env.GLOAMING_SOURCE ?? '../modulith-foundry'),
);
if (!existsSync(join(source, '.git')))
  throw new Error(
    `Gloaming checkout not found at ${source}. Set GLOAMING_SOURCE or pass --source PATH.`,
  );
const scratch = join(root, '.artifacts', `gloaming-build-${randomUUID()}`);
const checkout = join(scratch, 'source');
const staged = join(scratch, 'feed');
mkdirSync(staged, { recursive: true });
function run(command, args, cwd = root) {
  const result = spawnSync(command, args, {
    cwd,
    encoding: 'utf8',
    timeout: 600_000,
    maxBuffer: 16 * 1024 * 1024,
  });
  if (result.error || result.status !== 0)
    throw new Error(
      `${command} ${args.join(' ')} failed:\n${result.stdout ?? ''}\n${result.stderr ?? ''}`,
      { cause: result.error },
    );
  return result.stdout.trim();
}
try {
  run('git', ['clone', '--quiet', '--no-hardlinks', '--no-checkout', source, checkout]);
  run('git', ['checkout', '--quiet', '--detach', lock.revision], checkout);
  run('git', ['remote', 'set-url', 'origin', lock.repository], checkout);
  if (run('git', ['rev-parse', 'HEAD'], checkout) !== lock.revision)
    throw new Error('Unexpected source revision.');
  const packages = [];
  for (const family of readdirSync(join(checkout, 'src')).filter((n) =>
    n.startsWith('Gloaming.'),
  )) {
    for (const name of readdirSync(join(checkout, 'src', family)).filter((n) =>
      n.startsWith('Gloaming.'),
    )) {
      const project = join(checkout, 'src', family, name, `${name}.csproj`);
      if (!existsSync(project)) continue;
      console.log(`Packing ${name}`);
      run(
        'dotnet',
        [
          'pack',
          project,
          '-c',
          'Release',
          '-o',
          staged,
          '--nologo',
          '-m:1',
          `-p:Version=${lock.version}`,
          `-p:PackageVersion=${lock.version}`,
          '-p:ContinuousIntegrationBuild=true',
          '-p:BuildInParallel=false',
          '-p:RestoreDisableParallel=true',
        ],
        checkout,
      );
      const file = `${name}.${lock.version}.nupkg`;
      run('python3', [join(root, 'eng/normalize-nuget.py'), join(staged, file)]);
      packages.push({ id: name, file, sha256: hash(join(staged, file)) });
    }
  }
  if (!packages.length) throw new Error('No Gloaming library packages were found.');
  writeFileSync(
    join(staged, 'snapshot.json'),
    JSON.stringify({ ...lock, packages }, null, 2) + '\n',
  );
  renameSync(staged, feed);
  console.log(`Prepared ${packages.length} packages: ${lock.version}\nFeed: ${feed}`);
} finally {
  rmSync(scratch, { recursive: true, force: true });
}
