import assert from 'node:assert/strict';
import { mkdir, mkdtemp, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { readCgroupLimits } from './environment.mjs';

async function cgroupWithoutCpuMax(t) {
  const directory = await mkdtemp(join(tmpdir(), 'umbrine-cgroup-'));
  t.after(() => rm(directory, { recursive: true, force: true }));
  await writeFile(join(directory, 'memory.max'), 'max\n');
  await writeFile(join(directory, 'memory.swap.max'), '0\n');
  await writeFile(join(directory, 'pids.max'), '512\n');
  return directory;
}

void test('a missing limit file is recorded as null beside the other limits', async (t) => {
  const directory = await cgroupWithoutCpuMax(t);

  assert.deepEqual(await readCgroupLimits(directory), {
    'memory.max': 'max',
    'memory.swap.max': '0',
    'pids.max': '512',
    'cpu.max': null,
  });
});

void test('a read error other than a missing file still fails', async (t) => {
  const directory = await cgroupWithoutCpuMax(t);
  await mkdir(join(directory, 'cpu.max'));

  await assert.rejects(readCgroupLimits(directory), { code: 'EISDIR' });
});
