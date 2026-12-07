import assert from 'node:assert/strict';
import test from 'node:test';
import { isReleaseProposal } from './release-candidate.mjs';

const repository = 'oxface/umbrine';
const proposal = {
  number: 105,
  draft: false,
  base: { ref: 'main', repo: { full_name: repository } },
  head: {
    ref: 'release-please--branches--main--components--umbrine',
    repo: { full_name: repository },
  },
};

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
