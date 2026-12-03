import assert from 'node:assert/strict';
import test from 'node:test';
import { isReleaseProposal, selectReleaseCandidate } from './release-candidate.mjs';

const repository = 'oxface/umbrine';
const sha = 'a'.repeat(40);
const proposal = {
  number: 105,
  draft: false,
  base: { ref: 'main', repo: { full_name: repository } },
  head: {
    ref: 'release-please--branches--main--components--umbrine',
    repo: { full_name: repository },
  },
};
const merged = { ...proposal, merge_commit_sha: sha, merged_at: '2026-12-03T08:00:00Z' };
const snapshot = (version, headline = version) => ({
  props: `<Project><PropertyGroup><Version>${version}</Version></PropertyGroup></Project>`,
  manifest: JSON.stringify({ '.': version }),
  changelog: `# Changelog\n\n## [${headline}](compare/v0.3.0...v${headline})\n\n* A change\n`,
});

void test('only the ready same-repository Release Please proposal requests full PR validation', () => {
  const eligible = (pull, event = 'pull_request') => isReleaseProposal(event, repository, pull);
  assert(eligible(proposal));
  assert(!eligible(proposal, 'push'));
  for (const pull of [
    { ...proposal, draft: true },
    { ...proposal, head: { ...proposal.head, repo: { full_name: 'fork/umbrine' } } },
    { ...proposal, head: { ...proposal.head, ref: 'feat/ordinary-pr' } },
    { ...proposal, base: { ...proposal.base, ref: 'maintenance' } },
  ])
    assert(!eligible(pull));
});

void test('qualification accepts only a matching merged proposal and committed release metadata', () => {
  const before = snapshot('0.3.0');
  const after = snapshot('0.4.0');
  const qualify = (pulls, current = after) =>
    selectReleaseCandidate({ repository, sha, before, after: current, pulls });
  assert.deepEqual(qualify([merged]), { number: 105, version: '0.4.0', sha });
  assert.equal(qualify([], before), undefined);
  assert.equal(qualify([], snapshot('0.2.0')), undefined);
  for (const pulls of [
    [],
    [proposal],
    [{ ...merged, merge_commit_sha: 'b'.repeat(40) }],
    [merged, { ...merged, number: 106 }],
  ])
    assert.throws(() => qualify(pulls), /exact merge/);
  assert.throws(() => qualify([merged], { ...after, props: before.props }), /version/);
  assert.throws(() => qualify([merged], snapshot('0.4.0', '0.4.1')), /changelog/);
  assert.throws(
    () =>
      qualify([merged], {
        ...after,
        changelog: after.changelog.replace('* A change', '### Features'),
      }),
    /empty/,
  );
});
