import { spawn, spawnSync } from 'node:child_process';
import { statSync } from 'node:fs';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { homedir, tmpdir } from 'node:os';
import { delimiter, isAbsolute, join } from 'node:path';

const [command, ...args] = process.argv.slice(2);
const env = { ...process.env };
if (!command) throw new Error('Provide --trust or the hosted suite command.');
if (env.NODE_TLS_REJECT_UNAUTHORIZED === '0')
  throw new Error(
    'Hosted suites require Node TLS verification. Remove NODE_TLS_REJECT_UNAUTHORIZED=0.',
  );

if (process.platform === 'linux') {
  const userDirectory = homedir();
  const trust = join(userDirectory, '.aspnet', 'dev-certs', 'trust');
  env.SSL_CERT_DIR = [trust, env.SSL_CERT_DIR || '/etc/ssl/certs'].join(delimiter);

  // Chromium 146+ falls back to its XDG data directory. .NET 10 only discovers the legacy path.
  const legacyNss = join(userDirectory, '.pki', 'nssdb');
  const xdgData = isAbsolute(env.XDG_DATA_HOME || '')
    ? env.XDG_DATA_HOME
    : join(userDirectory, '.local', 'share');
  const legacyDb = statSync(legacyNss, { throwIfNoEntry: false });
  const browserNss = legacyDb?.isDirectory() ? legacyNss : join(xdgData, 'pki', 'nssdb');
  if (command === '--trust') await mkdir(browserNss, { recursive: true, mode: 0o700 });

  if (browserNss !== legacyNss || env.DOTNET_DEV_CERTS_NSSDB_PATHS) {
    const nssPaths = (env.DOTNET_DEV_CERTS_NSSDB_PATHS ?? '').split(delimiter).filter(Boolean);
    env.DOTNET_DEV_CERTS_NSSDB_PATHS = [...new Set([...nssPaths, browserNss])].join(delimiter);
  }
}

function devCerts(...options) {
  const result = spawnSync('dotnet', ['dev-certs', 'https', ...options], {
    env,
    stdio: 'inherit',
  });
  if (result.error) throw result.error;
  return result.status === 0;
}

if (command === '--trust') {
  process.exitCode = devCerts('--trust') ? 0 : 1;
} else if (!devCerts('--check', '--trust', '--quiet')) {
  console.error('Run pnpm test:certs to install the ASP.NET Core development certificate.');
  process.exitCode = 1;
} else {
  const directory = await mkdtemp(join(tmpdir(), 'umbrine-https-'));
  try {
    const certificate = join(directory, 'localhost.pem');
    if (!devCerts('--export-path', certificate, '--format', 'PEM', '--quiet'))
      throw new Error('Could not export the public development certificate.');
    env.UMBRINE_HTTPS_CERTIFICATE = certificate;
    if (env.NODE_EXTRA_CA_CERTS) {
      const previous = await readFile(env.NODE_EXTRA_CA_CERTS, 'utf8');
      const local = await readFile(certificate, 'utf8');
      const bundle = join(directory, 'node-ca.pem');
      await writeFile(bundle, previous.trimEnd() + '\n' + local);
      env.NODE_EXTRA_CA_CERTS = bundle;
    } else {
      env.NODE_EXTRA_CA_CERTS = certificate;
    }

    const child = spawn(command, args, { env, stdio: 'inherit' });
    const signals = ['SIGINT', 'SIGTERM'];
    const forward = Object.fromEntries(signals.map((name) => [name, () => child.kill(name)]));
    for (const name of signals) process.once(name, forward[name]);
    try {
      const code = await new Promise((resolve, reject) => {
        child.once('error', reject);
        child.once('exit', resolve);
      });
      process.exitCode = code ?? 1;
    } finally {
      for (const name of signals) process.removeListener(name, forward[name]);
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
}
