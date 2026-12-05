import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { parse } from 'yaml';

const workflow = parse(
  readFileSync(new URL('../../.github/workflows/qualify-release.yml', import.meta.url), 'utf8'),
);
const sha = 'a'.repeat(40);

void test('only a qualified release merge can run the isolated publication job', () => {
  assert.deepEqual(workflow.on, {
    push: { branches: ['main'], paths: ['.release-please-manifest.json'] },
  });
  assert.deepEqual(workflow.permissions, { contents: 'read' });
  const publisher = workflow.jobs.publish;
  assert.deepEqual(publisher.needs, ['candidate', 'qualify']);
  assert.match(publisher.if, /needs\.qualify\.result == 'success'/);
  assert.match(publisher.if, /needs\.candidate\.outputs\.number != ''/);
  assert.deepEqual(publisher.permissions, { contents: 'write', 'pull-requests': 'write' });
  assert.equal(publisher.environment, undefined);
  assert.equal(publisher.steps.length, 1);
  assert.equal(publisher.steps[0].uses, undefined);
});

function publish(t, mode, state = {}) {
  const dir = mkdtempSync(join(tmpdir(), 'umbrine-publish-test-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const trace = join(dir, 'trace');
  const statePath = join(dir, 'state.json');
  writeFileSync(trace, '');
  writeFileSync(statePath, JSON.stringify({ pending: true, ...state }));
  writeFileSync(
    join(dir, 'gh'),
    `#!${process.execPath}
const fs = require('node:fs');
const args = process.argv.slice(2);
const key = args.join(' ');
const { GITHUB_SHA: sha, MODE: mode, TRACE: trace, STATE: file } = process.env;
const state = JSON.parse(fs.readFileSync(file));
const out = (value) => console.log(JSON.stringify(value));
const save = () => fs.writeFileSync(file, JSON.stringify(state));
fs.appendFileSync(trace, key + '\\n');
const repo = 'repos/oxface/umbrine';
const tag = 'v0.4.0';
const ref = 'refs/tags/' + tag;
const labels = repo + '/issues/105/labels';
if (key === 'api ' + repo + '/git/matching-refs/tags/' + tag) {
  out(state.tag ? [{ ref, object: { type: 'commit', sha: state.tag } }] : []);
} else if (key === 'api ' + repo + '/releases/tags/' + tag) {
  if (!state.release) {
    console.error(mode === 'api-error' ? 'gh: HTTP 403' : 'gh: Not Found (HTTP 404)');
    process.exit(1);
  }
  out({ tag_name: tag, draft: false, prerelease: false, html_url: 'https://example.test/release' });
} else if (key === 'api -H Accept: application/vnd.github.raw+json ' + repo + '/contents/CHANGELOG.md?ref=' + sha) {
  console.log('# Changelog\\n\\n## [0.4.0](compare/v0.3.0...v0.4.0)\\n\\n### Fixes\\n\\n* Versioned fix\\n\\n## [0.3.0](older)\\n\\n* Older fix');
} else if (key === 'api --method POST ' + repo + '/git/refs -f ref=' + ref + ' -f sha=' + sha) {
  if (state.tag) process.exit(2);
  state.tag = sha;
  save();
} else if (key.startsWith('release create ' + tag + ' --repo oxface/umbrine --verify-tag --title ' + tag + ' --notes-file ')) {
  if (state.tag !== sha || state.release) process.exit(3);
  const notes = fs.readFileSync(args.at(-1), 'utf8');
  if (!notes.includes('* Versioned fix') || notes.includes('* Older fix')) process.exit(4);
  if (mode === 'release-error') process.exit(5);
  state.release = true;
  save();
} else if (key === 'api ' + labels) {
  out([...(state.pending ? [{ name: 'autorelease: pending' }] : []), ...(state.tagged ? [{ name: 'autorelease: tagged' }] : [])]);
} else if (key === 'api --method POST ' + labels + ' -f labels[]=autorelease: tagged') {
  state.tagged = true;
  save();
} else if (key === 'api --method DELETE ' + labels + '/autorelease%3A%20pending') {
  state.pending = false;
  save();
} else {
  console.error('Unexpected call: ' + key);
  process.exit(6);
}
`,
    { mode: 0o755 },
  );

  const result = spawnSync('bash', ['-c', workflow.jobs.publish.steps[0].run], {
    encoding: 'utf8',
    env: {
      PATH: `${dir}:${process.env.PATH}`,
      GITHUB_REPOSITORY: 'oxface/umbrine',
      GITHUB_SHA: sha,
      GITHUB_STEP_SUMMARY: join(dir, 'summary'),
      RUNNER_TEMP: dir,
      RELEASE_PR: '105',
      RELEASE_VERSION: '0.4.0',
      MODE: mode,
      STATE: statePath,
      TRACE: trace,
    },
  });
  assert.ifError(result.error);
  return {
    result,
    state: JSON.parse(readFileSync(statePath, 'utf8')),
    calls: readFileSync(trace, 'utf8'),
  };
}

void test('publication uses the exact merge SHA for the tag and notes, then marks the PR tagged', (t) => {
  const { result, state } = publish(t, 'normal');
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(state, { tag: sha, release: true, pending: false, tagged: true });
});

void test('retry reuses the exact tag and any already published release', (t) => {
  const partial = publish(t, 'release-error');
  assert.notEqual(partial.result.status, 0);
  assert.deepEqual(partial.state, { tag: sha, pending: true });
  const retry = publish(t, 'normal', partial.state);
  assert.equal(retry.result.status, 0, retry.result.stderr);
  assert.doesNotMatch(retry.calls, /POST .*git\/refs/);
  const repeated = publish(t, 'normal', retry.state);
  assert.equal(repeated.result.status, 0, repeated.result.stderr);
  assert.doesNotMatch(repeated.calls, /POST |DELETE |release create/);
});

void test('a conflicting tag or an unexpected API error prevents publication and label changes', (t) => {
  for (const [mode, state] of [
    ['normal', { tag: 'b'.repeat(40) }],
    ['api-error', {}],
  ]) {
    const attempt = publish(t, mode, state);
    assert.notEqual(attempt.result.status, 0);
    assert.doesNotMatch(attempt.calls, /POST |DELETE |release create/);
  }
});
