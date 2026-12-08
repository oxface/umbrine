import { createHash } from 'node:crypto';
import { appendFileSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, relative, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { isReleaseProposal, readChanges, readRepository, selectChecks } from './selection.mjs';

const { values } = parseArgs({
  options: {
    base: { type: 'string' },
    event: { type: 'string', default: process.env.GITHUB_EVENT_NAME ?? 'pull_request' },
    suite: { type: 'string', default: 'affected' },
    path: { type: 'string', multiple: true },
    output: { type: 'string', default: '.artifacts/ci' },
    'shards-per-group': { type: 'string', default: '1' },
  },
});
const root = resolve(import.meta.dirname, '../../..');
const { GITHUB_ACTIONS, GITHUB_EVENT_PATH, GITHUB_REPOSITORY } = process.env;
const pull =
  values.event === 'pull_request' && GITHUB_EVENT_PATH
    ? JSON.parse(readFileSync(GITHUB_EVENT_PATH, 'utf8')).pull_request
    : undefined;
// The ready Release Please PR runs the full suite; merging it publishes without retesting.
const releasePr = isReleaseProposal(values.event, GITHUB_REPOSITORY, pull);
const suite = releasePr ? 'full' : values.suite;
const { head, base, paths, fallback } = readChanges(root, {
  base: values.base ?? process.env.CI_BASE_SHA,
  event: values.event,
  paths: values.path,
  includeWorktree: !GITHUB_ACTIONS,
});
const repository = readRepository(root, {
  discoverSmoke: values.event === 'workflow_dispatch' && suite === 'smoke',
});
const plan = {
  version: 8,
  head,
  base: base ?? null,
  fallback: fallback ?? null,
  event: values.event,
  suite,
  releasePr,
  paths: [...new Set(paths)].sort((left, right) => left.localeCompare(right)),
  ...selectChecks(
    {
      paths,
      event: values.event,
      suite,
      fallback,
      releasePr,
      shardsPerGroup: Number(values['shards-per-group']),
    },
    repository,
  ),
};
const output = resolve(root, values.output);
for (const batch of plan.matrix.include)
  batch.testList = relative(
    root,
    resolve(output, 'browser-tests', `${batch.group}.txt`),
  ).replaceAll('\\', '/');
plan.id = createHash('sha256').update(JSON.stringify(plan)).digest('hex');
mkdirSync(output, { recursive: true });
writeFileSync(resolve(output, 'plan.json'), JSON.stringify(plan, null, 2) + '\n');
writeFileSync(
  resolve(output, 'browser-tests.txt'),
  [...new Set(plan.matrix.include.flatMap(listEntries))]
    .sort((left, right) => left.localeCompare(right))
    .join('\n') + '\n',
);
for (const batch of plan.matrix.include) {
  const path = resolve(root, batch.testList);
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, listEntries(batch).join('\n') + '\n');
}

function listEntries(batch) {
  return (
    batch.smokeCases?.map(({ selector }) => selector) ??
    batch.testFiles.map((file) => file.slice('tests/e2e/'.length))
  );
}

if (process.env.GITHUB_OUTPUT)
  appendFileSync(
    process.env.GITHUB_OUTPUT,
    `release_pr=${releasePr}\nbackend=${plan.backend}\nrelease_build=${plan.releaseBuild}\nbrowser=${plan.testFiles.length > 0}\nmatrix=${JSON.stringify({ include: plan.matrix.include.map(({ id, project, shard, testList }) => ({ id, project, shard, testList })) })}\n`,
  );
const groupSummary =
  [...new Map(plan.matrix.include.map((batch) => [batch.group, batch.testFiles.length]))]
    .map(([group, count]) => `${group}: ${count}`)
    .join(', ') || 'none';
if (process.env.GITHUB_STEP_SUMMARY)
  appendFileSync(
    process.env.GITHUB_STEP_SUMMARY,
    `## CI selection\n\nComparison: ${plan.base?.slice(0, 12) ?? 'unavailable'} → ${plan.head.slice(0, 12)} (${plan.paths.length} changed paths).\n\nRelease build: ${plan.releaseBuild ? 'selected' : 'skipped'}. Backend: ${plan.backend ? 'full verification' : plan.backendSmoke ? 'Debug architecture smoke' : 'skipped'}. Frontend: ${plan.webChecks.length} checks, ${plan.webBuilds.length} builds. Browser: ${plan.smokeOnly ? 'smoke cases' : 'complete files'} from ${plan.testFiles.length} files in ${plan.matrix.include.length} batches.\n\nGroups: ${groupSummary}.\n${fallback ? `\nFallback: ${fallback}.\n` : ''}\nFull paths and selection reasons are in the **ci-plan** artifact (\`plan.json\`).\n`,
  );
console.log(JSON.stringify(plan, null, 2));
