import assert from 'node:assert/strict';
import test from 'node:test';
import { hashKey, partialMatchKey, type QueryKey } from '@tanstack/react-query';
import { experienceKeys } from '../../apps/growth/src/features/experience/keys.ts';

const user = 'user';
const organization = 'organization';
// Slugs chosen to collide with the own-scope marker and the fixed segments of other keys.
const adversarial = ['own', 'person', 'policy', 'workspace', 'list', 'record', 'history', 'entry'];
const scopes: (string | undefined)[] = [undefined, ...adversarial];
const record = '0190d1a4-0000-7000-8000-000000000001';

function keysOf(personSlug: string | undefined): QueryKey[] {
  return [
    experienceKeys.workspace(user, organization, personSlug),
    experienceKeys.list(user, organization, personSlug),
    experienceKeys.record(user, organization, personSlug, record),
    experienceKeys.history(user, organization, personSlug, record),
    experienceKeys.historyEntry(user, organization, personSlug, record, record),
  ];
}

void test('own and person experience scopes are disjoint for adversarial slugs', () => {
  for (const scope of scopes) {
    const prefix = experienceKeys.scope(user, organization, scope);
    for (const other of scopes) {
      if (other === scope) continue;
      for (const key of keysOf(other)) {
        assert.equal(
          partialMatchKey(key, prefix),
          false,
          `${JSON.stringify(key)} must not match scope ${JSON.stringify(prefix)}`,
        );
        for (const own of keysOf(scope))
          assert.notEqual(hashKey(key), hashKey(own), `${JSON.stringify(key)} collides`);
      }
    }
    for (const key of keysOf(scope)) assert.equal(partialMatchKey(key, prefix), true);
  }
});

void test('experience policy invalidation never addresses a scoped record', () => {
  const policy = experienceKeys.policy(user, organization);
  for (const scope of scopes)
    for (const key of keysOf(scope)) assert.equal(partialMatchKey(key, policy), false);
});

void test('history pages and entries of one record stay distinct', () => {
  const entry = experienceKeys.historyEntry(user, organization, undefined, record, record);
  const page = [...experienceKeys.history(user, organization, undefined, record), 0, 25];
  assert.notEqual(hashKey(entry), hashKey(page));
  assert.equal(
    partialMatchKey(entry, experienceKeys.history(user, organization, undefined, record)),
    true,
  );
});
