import assert from 'node:assert/strict';
import test from 'node:test';
import { exclusionDisplay } from '../../apps/hiring/src/features/interview-content/library/exclusion-display.ts';

const labels = { untitled: 'Untitled', hidden: 'Hidden excluded content' };
const text = {
  name: 'Retries',
  prompt: 'Explain idempotent retries.',
  concepts: '',
  positiveSignals: '',
  redFlags: '',
  followUps: '',
};

void test('a withheld exclusion snapshot is shown as hidden without text', () => {
  assert.deepEqual(exclusionDisplay({ content: null }, labels), {
    name: 'Hidden excluded content',
    prompt: '',
    isHidden: true,
  });
});

void test('a visible exclusion snapshot shows its name and prompt', () => {
  assert.deepEqual(exclusionDisplay({ content: { text, criteria: [] } }, labels), {
    name: 'Retries',
    prompt: 'Explain idempotent retries.',
    isHidden: false,
  });
  assert.equal(
    exclusionDisplay({ content: { text: { ...text, name: '' }, criteria: [] } }, labels).name,
    'Untitled',
  );
});
