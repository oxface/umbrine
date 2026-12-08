import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { parse } from 'yaml';

const configuration = parse(
  readFileSync(fileURLToPath(new URL('../../../.github/dependabot.yml', import.meta.url)), 'utf8'),
);
const nuget = configuration.updates.find((update) => update['package-ecosystem'] === 'nuget');

void test('routes pre-1.0 Gloaming minor and major releases to manual adoption', () => {
  const ignored = nuget.ignore.find((rule) => rule['dependency-name'] === 'Gloaming.*');
  assert.deepEqual(ignored?.['update-types']?.sort(), [
    'version-update:semver-major',
    'version-update:semver-minor',
  ]);
});

void test('keeps only Gloaming patch updates in the automated group', () => {
  assert.deepEqual(nuget.groups.gloaming['update-types'], ['patch']);
});
