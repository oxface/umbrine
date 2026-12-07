// The ready same-repository Release Please PR is the release candidate. Its CI selects the full
// suite; merging it publishes the release without another qualification run.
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
