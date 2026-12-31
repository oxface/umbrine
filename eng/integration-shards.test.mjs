import assert from 'node:assert/strict';
import test from 'node:test';
import { integrationFilters } from './integration-shards.mjs';

void test('one shard runs every integration test', () => {
  assert.deepEqual(integrationFilters(1, 1), []);
});

void test('two shards complement each other', () => {
  const [include, ...included] = integrationFilters(1, 2);
  const [exclude, ...excluded] = integrationFilters(2, 2);

  assert.equal(include, '--filter-class');
  assert.equal(exclude, '--filter-not-class');
  assert.ok(included.length > 0);
  assert.deepEqual(included, excluded);
});

void test('a shard that no filter covers fails', () => {
  for (const [index, total] of [
    [1, 3],
    [3, 2],
    [2, 1],
    [0, 1],
    [0, 2],
    [1, 0],
    [Number('x'), 2],
    [1, Number('')],
  ])
    assert.throws(() => integrationFilters(index, total), /No integration shard/);
});
