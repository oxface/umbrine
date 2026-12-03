import { createHash } from 'node:crypto';
import { appendFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { dirname, relative, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { readChanges, readRepository, selectChecks } from './selection.mjs';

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
const root = resolve(import.meta.dirname, '../..');
const { head, base, paths, fallback, releaseMetadataOnly } = readChanges(root, {
  base: values.base ?? process.env.CI_BASE_SHA,
  event: values.event,
  paths: values.path,
  includeWorktree: !process.env.GITHUB_ACTIONS,
});
const repository = readRepository(root, {
  discoverSmoke: values.event === 'workflow_dispatch' && values.suite === 'smoke',
});
const plan = {
  version: 7,
  head,
  base: base ?? null,
  fallback: fallback ?? null,
  event: values.event,
  suite: values.suite,
  paths: [...new Set(paths)].sort((left, right) => left.localeCompare(right)),
  ...selectChecks(
    {
      paths,
      event: values.event,
      suite: values.suite,
      fallback,
      releaseMetadataOnly,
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
    `backend=${plan.backend}\nrelease_build=${plan.releaseBuild}\nbrowser=${plan.testFiles.length > 0}\nmatrix=${JSON.stringify({ include: plan.matrix.include.map(({ id, project, shard, testList }) => ({ id, project, shard, testList })) })}\n`,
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
