import assert from 'node:assert/strict';
import test from 'node:test';
import { defaultRevisionNumber } from '../../apps/hiring/src/shared/revisions/defaultRevision.ts';

void test('new references default to the working draft when both draft and published revisions exist', () => {
  assert.equal(defaultRevisionNumber({ draft: { number: 3 }, published: { number: 2 } }), '3');
});
void test('new references default to published content when no draft exists', () => {
  assert.equal(defaultRevisionNumber({ draft: null, published: { number: 2 } }), '2');
  assert.equal(
    defaultRevisionNumber({ publishedRevisions: [{ number: '2' }, { number: '10' }] }),
    '10',
  );
});
void test('an unloaded or empty revision list has no default', () => {
  assert.equal(defaultRevisionNumber(), '');
  assert.equal(defaultRevisionNumber({ publishedRevisions: [] }), '');
});
