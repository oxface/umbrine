import { execFile } from 'node:child_process';
import { connect } from 'node:net';
import { mkdir, rm, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import { promisify } from 'node:util';

const execute = promisify(execFile);
const repository = fileURLToPath(new URL('../../', import.meta.url));
const apphost = fileURLToPath(
  new URL('../../orchestration/e2e/Umbrine.E2E.AppHost.csproj', import.meta.url),
);

async function aspire(...args: string[]) {
  const result = await execute(
    'npm',
    [
      '--prefix',
      'orchestration/local',
      'run',
      'aspire',
      '--',
      ...args,
      '--apphost',
      apphost,
      '--non-interactive',
    ],
    { cwd: repository, timeout: 180_000, maxBuffer: 4 * 1024 * 1024 },
  );
  return result.stdout;
}

async function portOccupied(port: number): Promise<boolean> {
  return new Promise((resolve) => {
    const socket = connect({ host: '127.0.0.1', port });
    socket.once('connect', () => {
      socket.destroy();
      resolve(true);
    });
    socket.once('error', () => {
      socket.destroy();
      resolve(false);
    });
  });
}

export default async function setup() {
  const artifacts = new URL('../../.artifacts/', import.meta.url);
  const lock = new URL('e2e-run.lock/', artifacts);
  await mkdir(artifacts, { recursive: true });
  try {
    await mkdir(lock);
  } catch (error) {
    throw new Error(
      'The E2E AppHost is owned by another run (.artifacts/e2e-run.lock). Check its owner before removing a stale lock.',
      { cause: error },
    );
  }

  let attempted = false;
  const stop = async () => {
    if (attempted) await aspire('stop');
    await rm(lock, { recursive: true, force: true });
  };

  try {
    await writeFile(new URL('owner.json', lock), JSON.stringify({ pid: process.pid, apphost }));
    // Refuse reuse, and hold the exclusive lock until the owned stack has stopped.
    for (const port of [18443, 18444, 18445, 18081, 18025, 18208]) {
      if (await portOccupied(port))
        throw new Error(
          `E2E port ${port} is already occupied. Stop the dedicated E2E AppHost before running tests.`,
        );
    }

    attempted = true;
    await aspire('start');
    await aspire('wait', 'personnel-portal', '--timeout', '120');
    await aspire('wait', 'worker', '--timeout', '120');
    await aspire('wait', 'organization-portal', '--timeout', '120');
    return stop;
  } catch (error) {
    await stop().catch((cleanup) => console.error('E2E AppHost cleanup failed:', cleanup));
    throw error;
  }
}
