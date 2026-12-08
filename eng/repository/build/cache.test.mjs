import assert from 'node:assert/strict';
import test from 'node:test';
import { fingerprint } from './frontend-environment.mjs';

void test('frontend build fingerprints include public environment and platform without exposing values', () => {
  const original = { VITE_ORGANIZATION_ORIGIN: 'https://one.example', CI: 'true' };
  const first = fingerprint(original, 'linux', 'x64');
  assert.match(first, /^[a-f0-9]{64}$/);
  for (const key of [
    'VITE_ORGANIZATION_ORIGIN',
    'VITE_NEW_FEATURE',
    'NODE_ENV',
    'NODE_OPTIONS',
    'CI',
  ])
    assert.notEqual(first, fingerprint({ ...original, [key]: 'changed' }, 'linux', 'x64'), key);
  assert.notEqual(first, fingerprint(original, 'win32', 'x64'));
  assert.notEqual(first, fingerprint(original, 'linux', 'arm64'));
  assert.equal(
    first,
    fingerprint(
      {
        CI: 'true',
        VITE_ORGANIZATION_ORIGIN: original.VITE_ORGANIZATION_ORIGIN,
        UNRELATED_SECRET: 'private',
      },
      'linux',
      'x64',
    ),
  );
});
