import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { access, mkdir, mkdtemp, readdir, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { delimiter, join, resolve } from 'node:path';
import { test } from 'node:test';

const repository = resolve(import.meta.dirname, '../..');

void test(
  'pnpm perf:k6 keeps new startup evidence when certificate setup fails',
  { skip: process.platform === 'win32' },
  async (t) => {
    const runId = `certificate-preflight-${randomUUID()}`;
    const group = join(repository, '.artifacts', 'test-runs', runId);
    const reports = join(group, 'performance', 'k6');
    const priorId = 'a'.repeat(32);
    const prior = join(reports, priorId);
    const tools = await mkdtemp(join(tmpdir(), 'umbrine-certificate-preflight-'));
    t.after(async () => {
      await rm(group, { recursive: true, force: true });
      await rm(tools, { recursive: true, force: true });
    });
    await mkdir(prior, { recursive: true });
    const previous = {
      'host-outcome.json': JSON.stringify({ runId: priorId, status: 'passed', passed: true }),
      'metadata.json': JSON.stringify({ runId: priorId, status: 'passed' }),
      'measured.html': '<html>Previous report</html>',
      'api-process.jsonl': '{"rssKiB":1234}\n',
    };
    for (const [name, value] of Object.entries(previous)) await writeFile(join(prior, name), value);

    // Exercise the real certificate wrapper without requiring a machine-trusted certificate.
    await writeFile(
      join(tools, 'dotnet'),
      `#!/bin/sh
if [ "$1" = dev-certs ] && [ "$2" = https ]; then
  case "$3" in
    --check) exit 0 ;;
    --export-path) printf 'test certificate\\n' > "$4"; exit $? ;;
    *) exit 1 ;;
  esac
fi
if [ "$1" = test ]; then
  : > "$UMBRINE_TEST_DOTNET_TEST_MARKER"
  exit 1
fi
PATH="$UMBRINE_TEST_DOTNET_PATH" exec dotnet "$@"
`,
      { mode: 0o700 },
    );
    const missingBundle = join(tools, 'missing-ca-bundle.pem');
    const hostStarted = join(tools, 'dotnet-test-invoked');
    const result = spawnSync('pnpm', ['perf:k6', '--no-build'], {
      cwd: repository,
      encoding: 'utf8',
      timeout: 120_000,
      env: {
        ...process.env,
        PATH: [tools, process.env.PATH].join(delimiter),
        UMBRINE_TEST_DOTNET_PATH: process.env.PATH,
        UMBRINE_TEST_DOTNET_TEST_MARKER: hostStarted,
        NODE_TLS_REJECT_UNAUTHORIZED: '1',
        NODE_EXTRA_CA_CERTS: missingBundle,
        NX_DAEMON: 'false',
        UMBRINE_TEST_RUN_ID: runId,
      },
    });
    assert.ifError(result.error);
    const output = `${result.stdout}\n${result.stderr}`;
    assert.equal(result.status, 1, output);
    assert.match(output, /ENOENT:.*missing-ca-bundle\.pem/);
    await assert.rejects(access(hostStarted), { code: 'ENOENT' });

    const attempts = (await readdir(reports)).filter((id) => id !== priorId);
    assert.equal(attempts.length, 1, 'the failed launch must have its own attempt');
    const [attemptId] = attempts;
    const directory = join(reports, attemptId);
    assert.match(attemptId, /^[a-f0-9]{32}$/);
    const outcome = JSON.parse(await readFile(join(directory, 'host-outcome.json'), 'utf8'));
    assert.equal(outcome.runId, attemptId);
    assert.equal(outcome.stage, 'startup');
    assert.equal(outcome.passed, false);
    assert.match(outcome.status, /^(failed|incomplete)$/);
    assert.deepEqual(await readdir(directory), ['host-outcome.json']);
    for (const [name, value] of Object.entries(previous))
      assert.equal(await readFile(join(prior, name), 'utf8'), value);
  },
);
