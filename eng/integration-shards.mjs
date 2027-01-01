// Divides the integration tests between the two `ci / integration` jobs. They are one project, so
// classes are divided, not projects. Job 1 runs the classes that match a pattern, job 2 all others:
// both filters come from this list, so every test runs exactly once and a new class needs no entry.
// Move a pattern when one job becomes much slower than the other.
const patterns = ['Umbrine.IntegrationTests.Growth*', 'Umbrine.IntegrationTests.Interview*'];

export function integrationFilters(index, total) {
  if (total === 1 && index === 1) return [];
  if (total === 2 && index === 1) return ['--filter-class', ...patterns];
  if (total === 2 && index === 2) return ['--filter-not-class', ...patterns];

  throw new Error(
    `No integration shard ${index} of ${total}. eng/integration-shards.mjs divides the tests into 1 or 2.`,
  );
}
