import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { test } from 'node:test';

const repository = resolve(import.meta.dirname, '../../..');
const script = join(import.meta.dirname, 'pre-commit/check-staged.mjs');
const dotnet = !spawnSync('dotnet', ['--version']).error;

// Runs the hook as Git invokes it, against a fixture whose staged C# source is formatted.
function checkStaged(prepare) {
  const root = mkdtempSync(join(tmpdir(), 'umbrine-staged-fixture-'));
  const write = (path, text) => {
    mkdirSync(dirname(join(root, path)), { recursive: true });
    writeFileSync(join(root, path), text);
  };
  const git = (...args) => execFileSync('git', ['-C', root, ...args], { encoding: 'utf8' });
  try {
    git('init', '--quiet', '--initial-branch=main');
    for (const file of ['global.json', '.config/dotnet-tools.json'])
      write(file, readFileSync(join(repository, file), 'utf8'));
    git('add', '--all');
    git(
      '-c',
      'user.name=Owner',
      '-c',
      'user.email=owner@example.test',
      '-c',
      'commit.gpgSign=false',
      'commit',
      '--quiet',
      '--message=fixture',
    );
    write('Fixture.cs', 'public class Fixture { }\n');
    git('add', 'Fixture.cs');
    prepare(git, write);
    const index = git('ls-files', '--stage');
    const result = spawnSync(process.execPath, [script], {
      cwd: root,
      encoding: 'utf8',
      env: {
        ...process.env,
        GIT_DIR: join(root, '.git'),
        GIT_INDEX_FILE: join(root, '.git/index'),
      },
    });
    assert.equal(git('ls-files', '--stage'), index);
    return { status: result.status, output: result.stdout + result.stderr };
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
}

void test(
  'CSharpier resolves only from the staged tool manifest',
  { skip: !dotnet && 'dotnet is not installed' },
  () => {
    const staged = checkStaged(() => {});
    assert.equal(staged.status, 0, staged.output);

    // The manifest remains in the working tree, but the commit would not contain it.
    const removed = checkStaged((git) =>
      git('rm', '--quiet', '--cached', '.config/dotnet-tools.json'),
    );
    assert.notEqual(removed.status, 0, removed.output);
    assert.match(removed.output, /No staged \.NET tool manifest/);
  },
);

void test(
  'oxlint accepts a commit of ignored files alone and refuses a staged lint error',
  { skip: !dotnet && 'dotnet is not installed' },
  () => {
    const source = 'debugger;\n';
    const ignored = checkStaged((git, write) => {
      write('src/generated/api.d.ts', source);
      git('add', 'src/generated/api.d.ts');
    });
    assert.equal(ignored.status, 0, ignored.output);

    const refused = checkStaged((git, write) => {
      write('src/generated/api.d.ts', source);
      write('src/fixture.mjs', source);
      git('add', 'src');
    });
    assert.notEqual(refused.status, 0, refused.output);
    assert.match(refused.output, /no-debugger/);
  },
);
