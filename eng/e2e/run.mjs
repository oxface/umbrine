import { resolve } from 'node:path';
import { runBrowserBatch } from './supervisor.mjs';

const cwd = resolve(import.meta.dirname, '../..');
const signal = new AbortController();
for (const name of ['SIGINT', 'SIGTERM'])
  process.once(name, () => signal.abort(new Error(`Interrupted by ${name}`)));

if (process.platform === 'win32') {
  console.error('The E2E pilot requires a Unix process group. Use Linux, macOS, or WSL.');
  process.exitCode = 1;
} else {
  try {
    await runBrowserBatch({
      cwd,
      artifacts: resolve(cwd, 'e2e-diagnostics'),
      runtime: {
        command: 'dotnet',
        args: [
          'test',
          '--project',
          'tests/Umbrine.AppHostTests/Umbrine.AppHostTests.csproj',
          '--configuration',
          'Release',
          '--no-build',
          '--no-restore',
          '--explicit',
          'only',
          '--filter-class',
          'Umbrine.AppHostTests.HostedBrowserTests',
          '--show-live-output',
          'on',
        ],
      },
      browser: { command: 'pnpm', args: ['exec', 'playwright', 'test', ...process.argv.slice(2)] },
      signal: signal.signal,
      startupMs: 5 * 60_000,
      browserMs: 22 * 60_000,
      shutdownMs: 45_000,
    });
  } catch (error) {
    console.error(error);
    process.exitCode = 1;
  }
}
