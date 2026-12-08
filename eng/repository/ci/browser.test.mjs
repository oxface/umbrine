import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { delimiter, join } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

const launcher = fileURLToPath(new URL('browser.mjs', import.meta.url));
const linuxOnly = { skip: process.platform !== 'linux' };

function runBatch({ smokeOnly, runner }) {
  const directory = mkdtempSync(join(tmpdir(), 'umbrine-browser-deadline-'));
  const bin = join(directory, 'bin');
  const plan = join(directory, '.artifacts', 'ci');
  try {
    mkdirSync(bin);
    mkdirSync(plan, { recursive: true });
    writeFileSync(join(plan, 'plan.json'), JSON.stringify({ id: 'plan-id', smokeOnly }));
    // Run GNU timeout with a short deadline while recording the production limit.
    writeFileSync(
      join(bin, 'timeout'),
      `#!/bin/sh
printf 'deadline=%s\\n' "$3"
shift 3
timeout_path=$(PATH="$UMBRINE_BROWSER_TEST_PATH" command -v timeout)
exec "$timeout_path" --verbose --kill-after=1s 1s "$@"
`,
      { mode: 0o700 },
    );
    writeFileSync(join(bin, 'pnpm'), `#!/bin/sh\n${runner}\n`, { mode: 0o700 });
    const path = process.env.PATH;
    return spawnSync(process.execPath, [launcher], {
      cwd: directory,
      env: {
        ...process.env,
        PATH: [bin, path].join(delimiter),
        UMBRINE_BROWSER_TEST_PATH: path,
        CI_PROJECT: 'e2e-personnel',
        CI_SHARD: '1/1',
        CI_TEST_LIST: 'browser-tests/personnel.txt',
      },
      encoding: 'utf8',
      timeout: 5_000,
    });
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
}

void test('hung smoke batches exit with a timeout and retain emitted output', linuxOnly, () => {
  const result = runBatch({ smokeOnly: true, runner: "printf 'started\\n'\nexec sleep 30" });
  assert.equal(result.status, 124, result.stderr);
  assert.match(result.stdout, /deadline=15m\nstarted/);
});

void test('complete batches stream output and preserve normal failure codes', linuxOnly, () => {
  const result = runBatch({ smokeOnly: false, runner: 'printf "%s\\n" "$@"\nexit 23' });
  assert.equal(result.status, 23, result.stderr);
  assert.match(result.stdout, /deadline=32m/);
  assert.match(result.stdout, /--outputStyle=stream/);
  assert.match(result.stdout, /Playwright__TestList=browser-tests\/personnel\.txt/);
});
