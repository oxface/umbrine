import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { appendFileSync, readFileSync } from 'node:fs';
import { readProductVersion } from '../build-info.ts';

function isReleaseBranch(repository, pull) {
  return (
    repository === 'oxface/umbrine' &&
    pull?.base?.ref === 'main' &&
    pull.base.repo?.full_name === repository &&
    pull.head?.ref === 'release-please--branches--main--components--umbrine' &&
    pull.head.repo?.full_name === repository
  );
}

export function isReleaseProposal(event, repository, pull) {
  return event === 'pull_request' && pull?.draft === false && isReleaseBranch(repository, pull);
}

function stableVersion({ props, manifest }) {
  const version = readProductVersion(props);
  const match = manifest.match(/^\s*\{\s*"\."\s*:\s*"([^"\\]+)"\s*\}\s*$/);
  assert(/^[0-9]+\.[0-9]+\.[0-9]+$/.test(version), 'Expected a stable product version');
  assert(
    match?.[1] === version && JSON.parse(manifest)['.'] === version,
    'Release manifest and product version disagree',
  );
  return version;
}

export function selectReleaseCandidate({ repository, sha, before, after, pulls }) {
  assert.match(sha, /^[a-f0-9]{40}$/);
  const previous = stableVersion(before);
  const version = stableVersion(after);
  const left = previous.split('.').map(BigInt);
  const right = version.split('.').map(BigInt);
  const changed = right.findIndex((part, index) => part !== left[index]);
  // A noop or a metadata revert is not a new candidate.
  if (changed < 0 || right[changed] < left[changed]) return undefined;

  const matches = pulls.filter(
    (pr) => pr.merge_commit_sha === sha && pr.merged_at && isReleaseBranch(repository, pr),
  );
  const [pr] = matches;
  assert(
    matches.length === 1 && Number.isSafeInteger(pr.number) && pr.number > 0,
    'Expected the exact merge of one Release Please PR',
  );

  const [, latest, ...older] = after.changelog.split(/^## /m);
  const [heading, ...notes] = latest?.split('\n') ?? [];
  assert(
    heading?.startsWith(`[${version}](`) && heading.includes(`...v${version})`),
    'Latest changelog section must match the candidate version',
  );
  assert(
    notes.some((line) => line.trim() && !line.trimStart().startsWith('#')),
    'Candidate changelog section is empty',
  );
  assert(
    !older.some((section) => section.startsWith(`[${version}](`)),
    'Candidate changelog repeats the version',
  );
  return { number: pr.number, version, sha };
}

if (import.meta.main) {
  const { GITHUB_REPOSITORY: repository, GITHUB_SHA: sha, GITHUB_OUTPUT: output } = process.env;
  assert(sha && output && /^[a-f0-9]{40}$/.test(sha), 'Missing qualification run context');
  const git = (...args) => execFileSync('git', args, { encoding: 'utf8' });
  assert.equal(git('rev-parse', 'HEAD').trim(), sha, 'Checkout must match the merge push');
  const read = (revision) => ({
    props: git('show', `${revision}:Version.props`),
    manifest: git('show', `${revision}:.release-please-manifest.json`),
    changelog: git('show', `${revision}:CHANGELOG.md`),
  });
  const candidate = selectReleaseCandidate({
    repository,
    sha,
    before: read(`${sha}^1`),
    after: read(sha),
    pulls: JSON.parse(readFileSync(0, 'utf8')),
  });
  if (candidate) {
    appendFileSync(output, `number=${candidate.number}\nversion=${candidate.version}\n`);
    console.log(`Qualifying PR #${candidate.number}, v${candidate.version}, at ${candidate.sha}`);
  } else {
    console.log('No advancing release version at this merge.');
  }
}
