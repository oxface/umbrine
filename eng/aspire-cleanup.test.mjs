import assert from 'node:assert/strict';
import test from 'node:test';
import { findAbandonedContainers } from './aspire-cleanup.mjs';

const machine = 'a'.repeat(64);
const boot = '12345678-1234-1234-1234-123456789abc';
const previousBoot = '12345678-1234-1234-1234-123456789def';

function container(digit, overrides = {}) {
  return {
    id: digit.repeat(64),
    owner: `${machine}/${boot}/101`,
    creator: '102',
    started: '2026-11-18T08:36:27Z',
    persistent: 'false',
    ...overrides,
  };
}

void test('reaps a dead Umbrine session and its unlabelled tunnel by exact DCP identity', () => {
  const database = container('1');
  const tunnel = container('2', { owner: '' });
  const otherSession = container('3', { owner: '', started: '2026-11-18T08:38:09Z' });
  const persistent = container('4', { persistent: 'true' });
  assert.deepEqual(
    findAbandonedContainers(
      [database, tunnel, otherSession, persistent],
      machine,
      boot,
      () => false,
    ),
    [database.id, tunnel.id],
  );
});

void test('keeps the session while its AppHost or DCP creator could still be alive', () => {
  for (const live of [101, 102]) {
    assert.deepEqual(
      findAbandonedContainers([container('1')], machine, boot, (pid) => pid === live),
      [],
    );
  }
});

void test('reaps after reboot and skips unclear or foreign ownership', () => {
  const rebooted = container('1', { owner: `${machine}/${previousBoot}/101` });
  const foreign = container('2', { owner: `${'b'.repeat(64)}/${boot}/201`, creator: '202' });
  const unmarked = container('3', { owner: '', creator: '302' });
  const invalidBoot = container('6', { owner: `${machine}/${'-'.repeat(36)}/601`, creator: '602' });
  const conflicting = [
    container('4', { creator: '402' }),
    container('5', {
      creator: '402',
      owner: `${machine}/${boot}/403`,
    }),
  ];
  assert.deepEqual(
    findAbandonedContainers(
      [rebooted, foreign, unmarked, invalidBoot, ...conflicting],
      machine,
      boot,
      () => true,
    ),
    [rebooted.id],
  );
});
