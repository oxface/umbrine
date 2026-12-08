import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import {
  mkdirSync,
  mkdtempSync,
  readdirSync,
  readFileSync,
  rmSync,
  statSync,
  writeFileSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

const script = 'tools/baseline-import/prepare-baseline-import.py';

function stage(output, run) {
  const directory = mkdtempSync(join(tmpdir(), 'baseline-import-'));
  try {
    const people = join(directory, 'people.csv');
    writeFileSync(
      people,
      'person_source_key_v1,display_name,contact_email\nP-1,Synthetic Person,synthetic@example.test\n',
    );
    return run(directory, (...args) =>
      spawnSync('python3', [script, '--output', join(directory, output), ...args, people], {
        encoding: 'utf8',
      }),
    );
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
}

void test('stages a private directory and owner-only files even under a permissive umask', () => {
  const previous = process.umask(0o000);
  try {
    stage('batches', (directory, run) => {
      const result = run();
      assert.equal(result.status, 0, result.stderr);

      const output = join(directory, 'batches');
      assert.equal(statSync(output).mode & 0o777, 0o700);
      const names = readdirSync(output).sort();
      assert.deepEqual(names, ['001-people-01.csv', 'progress.csv']);
      for (const name of names) assert.equal(statSync(join(output, name)).mode & 0o777, 0o600);
      assert.match(readFileSync(join(output, '001-people-01.csv'), 'utf8'), /Synthetic Person/);
    });
  } finally {
    process.umask(previous);
  }
});

void test('refuses to stage into an existing directory', () => {
  stage('batches', (directory, run) => {
    mkdirSync(join(directory, 'batches'));
    const result = run();
    assert.notEqual(result.status, 0);
    assert.deepEqual(readdirSync(join(directory, 'batches')), []);
  });
});
