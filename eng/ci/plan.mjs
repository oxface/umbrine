import { createHash } from 'node:crypto';
import { appendFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { readChanges, readRepository, selectChecks } from './selection.mjs';

const { values } = parseArgs({
  options: {
    base: { type: 'string' },
    event: { type: 'string', default: process.env.GITHUB_EVENT_NAME ?? 'pull_request' },
    suite: { type: 'string', default: 'affected' },
    path: { type: 'string', multiple: true },
    output: { type: 'string', default: '.artifacts/ci' },
    batches: { type: 'string', default: '2' },
  },
});
const root = resolve(import.meta.dirname, '../..');
const { head, base, paths, fallback } = readChanges(root, {
  base: values.base ?? process.env.CI_BASE_SHA,
  event: values.event,
  paths: values.path,
  includeWorktree: !process.env.GITHUB_ACTIONS,
});
const repository = readRepository(root);
const plan = {
  version: 3,
  head,
  base: base ?? null,
  event: values.event,
  suite: values.suite,
  paths: [...new Set(paths)].sort((left, right) => left.localeCompare(right)),
  ...selectChecks(
    { paths, event: values.event, suite: values.suite, fallback, batches: Number(values.batches) },
    repository,
  ),
};
plan.id = createHash('sha256').update(JSON.stringify(plan)).digest('hex');
const output = resolve(root, values.output);
mkdirSync(output, { recursive: true });
writeFileSync(resolve(output, 'plan.json'), JSON.stringify(plan, null, 2) + '\n');
writeFileSync(
  resolve(output, 'browser-tests.txt'),
  plan.testFiles.map((file) => file.slice('tests/e2e/'.length)).join('\n') + '\n',
);
if (process.env.GITHUB_OUTPUT)
  appendFileSync(
    process.env.GITHUB_OUTPUT,
    `backend=${plan.backend}\nbrowser=${plan.testFiles.length > 0}\nmatrix=${JSON.stringify(plan.matrix)}\n`,
  );
if (process.env.GITHUB_STEP_SUMMARY)
  appendFileSync(
    process.env.GITHUB_STEP_SUMMARY,
    `## CI selection\n\nComparison: ${plan.base?.slice(0, 12) ?? 'unavailable'} → ${plan.head.slice(0, 12)} (${plan.paths.length} changed paths).\n\nBackend: ${plan.backend ? 'full' : 'skipped'}. Frontend: ${plan.webChecks.length} checks, ${plan.webBuilds.length} builds. Browser: ${plan.testFiles.length} files in ${plan.matrix.include.length} batches.\n${fallback ? `\nFallback: ${fallback}.\n` : ''}\nFull paths and selection reasons are in the **ci-plan** artifact (\`plan.json\`).\n`,
  );
console.log(JSON.stringify(plan, null, 2));
