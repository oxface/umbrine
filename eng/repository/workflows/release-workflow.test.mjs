import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { parse } from 'yaml';

const read = (path) => readFileSync(new URL(`../../../${path}`, import.meta.url), 'utf8');
const workflow = parse(read('.github/workflows/release.yml'));
const config = JSON.parse(read('release-please-config.json'));
const sha = 'a'.repeat(40);

function bash(t, script, env) {
  const dir = mkdtempSync(join(tmpdir(), 'umbrine-release-test-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const output = join(dir, 'output');
  const summary = join(dir, 'summary');
  writeFileSync(output, '');
  writeFileSync(summary, '');
  const result = spawnSync('bash', ['-e', '-c', script], {
    env: {
      PATH: process.env.PATH,
      GITHUB_REPOSITORY: 'oxface/umbrine',
      GITHUB_OUTPUT: output,
      GITHUB_STEP_SUMMARY: summary,
      ...env,
    },
    encoding: 'utf8',
  });
  return {
    ...result,
    output: readFileSync(output, 'utf8'),
    summary: readFileSync(summary, 'utf8'),
  };
}

void test('merging a validated release PR tags a draft and publishes it without another qualification run', () => {
  assert.deepEqual(Object.keys(workflow.on).sort(), ['push', 'workflow_dispatch']);
  assert.deepEqual(workflow.on.push, { branches: ['main'] });
  assert.deepEqual(workflow.permissions, { contents: 'read' });
  assert.deepEqual(workflow.concurrency, { group: 'release', 'cancel-in-progress': false });
  assert.deepEqual(Object.keys(workflow.jobs), ['release-please', 'select', 'announce']);
  assert.doesNotMatch(JSON.stringify(workflow), /ci-plan|repository-checks|ci-browsers/);

  assert.match(workflow.jobs['release-please'].if, /^github\.event_name == 'push' && /);
  const [proposal] = workflow.jobs['release-please'].steps;
  assert.match(proposal.uses, /^googleapis\/release-please-action@[a-f0-9]{40}$/);
  assert.equal(proposal.with['skip-github-release'], undefined);
  assert.equal(config.draft, true);
  assert.equal(config['force-tag-creation'], true);
  // Refreshes of a draft release PR defer validation; marking it ready runs the full suite.
  assert.equal(config['draft-pull-request'], true);

  const announce = workflow.jobs.announce;
  assert.equal(announce.needs, 'select');
  assert.deepEqual(announce.permissions, { contents: 'write' });
  assert.equal(
    announce.steps[0].run,
    'gh release edit "$TAG" --repo "$GITHUB_REPOSITORY" --draft=false --latest=true',
  );
});

void test('release selection accepts only a created or requested stable tag on main', (t) => {
  const select = workflow.jobs.select;
  assert.equal(select.needs, 'release-please');
  assert.deepEqual(select.permissions, {
    actions: 'read',
    contents: 'read',
    'pull-requests': 'read',
  });
  assert.match(select.if, /needs\.release-please\.result == 'skipped'/);
  const script = select.steps.find(({ id }) => id === 'select').run;
  // A fork PR can reuse the release branch name and head commit but runs only the affected
  // suite, so the run lookup keeps runs from this repository alone.
  assert.match(
    script,
    /--jq '\.workflow_runs\[\] \| select\(\.head_repository\.full_name == "oxface\/umbrine"\) \| \.id'/,
  );
  // The stub answers each lookup with its already filtered `--jq` result.
  const gh = `gh() {
  [[ "$1" == api ]] || return 99
  case "$2" in
    repos/oxface/umbrine/git/ref/tags/*) printf '%s\\n' "$TAG_SHA" ;;
    "repos/oxface/umbrine/compare/main...$TAG_SHA") printf '%s\\n' "$COMPARE" ;;
    "repos/oxface/umbrine/commits/$TAG_SHA/pulls") printf '%s\\n' "$PULL" ;;
    "repos/oxface/umbrine/actions/workflows/ci.yml/runs?event=pull_request&branch=release-please--branches--main--components--umbrine&head_sha=$PR_HEAD&status=success&per_page=100")
      [[ "$RUNS" != fail ]] || return 97
      printf '%s\\n' "$RUNS" ;;
    repos/oxface/umbrine/actions/runs/*/jobs?per_page=100)
      local run="\${2#repos/oxface/umbrine/actions/runs/}"
      local conclusion="JOB_\${run%%/*}"
      printf '%s\\n' "\${!conclusion:-}" ;;
    *) return 98 ;;
  esac
}
`;
  const head = 'b'.repeat(40);
  const run = (env) =>
    bash(t, gh + script, {
      GITHUB_EVENT_NAME: 'push',
      GITHUB_SERVER_URL: 'https://github.com',
      REQUESTED_TAG: '',
      CREATED_TAG: '',
      TAG_SHA: sha,
      COMPARE: 'identical',
      PULL: `130 ${head}`,
      PR_HEAD: head,
      // A draft refresh run reports no `Repository integrity` job; the ready run passed.
      RUNS: '11\n12',
      JOB_11: '',
      JOB_12: 'success',
      ...env,
    });

  const quiet = run({});
  assert.equal(quiet.status, 0, quiet.stderr);
  assert.equal(quiet.output, '');

  const created = run({ CREATED_TAG: 'v0.4.0' });
  assert.equal(created.status, 0, created.stderr);
  assert.equal(created.output, `tag=v0.4.0\nversion=0.4.0\nsha=${sha}\n`);
  assert.match(
    created.summary,
    new RegExp(`release PR #130 head \`${head}\` passed full validation in .*/actions/runs/12\\n$`),
  );

  const recovery = run({
    GITHUB_EVENT_NAME: 'workflow_dispatch',
    REQUESTED_TAG: 'v0.4.0',
    CREATED_TAG: 'v9.9.9',
    COMPARE: 'behind',
  });
  assert.equal(recovery.status, 0, recovery.stderr);
  assert.equal(recovery.output, `tag=v0.4.0\nversion=0.4.0\nsha=${sha}\n`);

  for (const [env, message] of [
    [
      { GITHUB_EVENT_NAME: 'workflow_dispatch', REQUESTED_TAG: '0.4.0' },
      /not an Umbrine release tag/,
    ],
    [{ GITHUB_EVENT_NAME: 'workflow_dispatch', REQUESTED_TAG: 'v0.4.0-rc.1' }, /not an Umbrine/],
    [{ CREATED_TAG: 'v0.4.0', TAG_SHA: '' }, /lightweight tag of a commit/],
    [{ CREATED_TAG: 'v0.4.0', COMPARE: 'diverged' }, /commit on main/],
    [{ CREATED_TAG: 'v0.4.0', PULL: '' }, /not the merge of a release PR/],
    [{ CREATED_TAG: 'v0.4.0', RUNS: '' }, /#130 head b{40} has no successful full validation/],
    [{ CREATED_TAG: 'v0.4.0', JOB_12: 'failure' }, /has no successful full validation/],
  ]) {
    const rejected = run(env);
    assert.equal(rejected.status, 1, rejected.stderr);
    assert.match(rejected.stdout, message);
    assert.equal(rejected.output, '');
  }

  // An unavailable validation lookup refuses publication instead of skipping the check.
  const unavailable = run({ CREATED_TAG: 'v0.4.0', RUNS: 'fail' });
  assert.notEqual(unavailable.status, 0);
  assert.equal(unavailable.output, '');
});
