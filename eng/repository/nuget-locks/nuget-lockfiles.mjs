import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { appendFileSync, mkdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseLock, verifyLockRepair } from './nuget-lock-policy.mjs';

const message = 'chore(deps): refresh solution NuGet locks';
const git = (root, ...args) =>
  execFileSync('git', args, { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });

export function trackedLocks(root) {
  return git(root, 'ls-files', '-z', '--', '**/packages.lock.json').split('\0').filter(Boolean);
}

export function restore(root, refresh = false) {
  execFileSync(
    'dotnet',
    [
      'restore',
      'Umbrine.slnx',
      '--disable-parallel',
      ...(refresh ? ['--force-evaluate', '-p:RestoreLockedMode=false'] : ['--locked-mode']),
    ],
    { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'], maxBuffer: 8 * 1024 * 1024 },
  );
}

export function refreshLocks(root) {
  restore(root, true);
  restore(root);
}

export function prepare(root, head) {
  assert.match(head, /^[a-f0-9]{40}$/);
  assert.equal(git(root, 'rev-parse', 'HEAD').trim(), head, 'Checkout must match the PR head');
  try {
    restore(root);
    return { version: 1, head, files: [] };
  } catch (error) {
    const output = `${error.stdout ?? ''}\n${error.stderr ?? ''}`;
    if (!/\bNU1004\b/.test(output)) throw error;
  }

  refreshLocks(root);
  const allowed = new Set(trackedLocks(root));
  const paths = git(root, 'diff', '--name-only', '-z', 'HEAD').split('\0').filter(Boolean);
  assert(
    paths.every((path) => allowed.has(path)),
    'Restore changed a file outside NuGet locks',
  );
  return {
    version: 1,
    head,
    files: paths.map((path) => ({ path, content: readFileSync(resolve(root, path), 'utf8') })),
  };
}

export function validateCandidate(candidate, head, allowedPaths) {
  assert.equal(candidate.version, 1, 'Unknown lock artifact version');
  assert.equal(candidate.head, head, 'Artifact belongs to a different PR head');
  assert.match(head, /^[a-f0-9]{40}$/);
  assert(Array.isArray(candidate.files) && candidate.files.length <= allowedPaths.length);
  const allowed = new Set(allowedPaths);
  const seen = new Set();
  let bytes = 0;
  for (const file of candidate.files) {
    assert(allowed.has(file.path) && !seen.has(file.path), 'Untracked or duplicate lock path');
    assert.equal(typeof file.content, 'string');
    bytes += Buffer.byteLength(file.content);
    assert(bytes <= 4 * 1024 * 1024, 'Lock artifact exceeds the size limit');
    const lock = parseLock(file.content);
    // Commit only text whose JSON reading is unambiguous, such as no duplicate keys.
    assert(file.content === JSON.stringify(lock, null, 2), 'Lock is not in canonical NuGet form');
    seen.add(file.path);
  }
}

// The candidate comes from a job that restored PR-controlled code, so read every fact that judges
// it from GitHub at the exact merge base and head, never from the candidate artifact. Every tracked
// lock at the head is read: Dependabot's own updates record the versions it introduced.
async function repairEvidence(api, pr, head, paths) {
  const read = async (path, ref) => {
    const file = await api(
      `/contents/${path.split('/').map(encodeURIComponent).join('/')}?ref=${ref}`,
    );
    assert(
      file?.type === 'file' && file.encoding === 'base64',
      `${path} is not readable at ${ref}`,
    );
    return Buffer.from(file.content, 'base64').toString('utf8');
  };
  assert.match(pr.base?.sha ?? '', /^[a-f0-9]{40}$/);
  const comparison = await api(`/compare/${pr.base.sha}...${head}`);
  const mergeBase = comparison?.merge_base_commit?.sha;
  assert.match(mergeBase ?? '', /^[a-f0-9]{40}$/, 'Unknown merge base');

  return {
    baseProps: await read('Directory.Packages.props', mergeBase),
    headProps: await read('Directory.Packages.props', head),
    headLocks: new Map(
      await Promise.all(paths.map(async (path) => [path, await read(path, head)])),
    ),
  };
}

function requireDependabot(pr, repository) {
  assert.equal(pr.user?.login, 'dependabot[bot]', 'Only Dependabot PRs can be repaired');
  assert.equal(pr.head?.repo?.full_name, repository, 'Fork PRs cannot be repaired');
  assert.equal(pr.base?.repo?.full_name, repository);
  assert.equal(pr.base?.ref, 'main');
  assert.match(pr.head.ref, /^dependabot\/nuget\/[A-Za-z0-9._/-]+$/);
  assert(!pr.head.ref.includes('..'), 'Invalid Dependabot branch');
}

export async function publish(
  candidate,
  { repository, number, head, allowedPaths, trustedLocks, api },
) {
  assert.match(repository, /^[A-Za-z0-9_.-]+\/[A-Za-z0-9_.-]+$/);
  assert(Number.isSafeInteger(number) && number > 0);
  validateCandidate(candidate, head, allowedPaths);
  if (!candidate.files.length) return { skipped: 'Locks already match' };

  const pr = await api(`/pulls/${number}`);
  requireDependabot(pr, repository);
  if (pr.state !== 'open') return { skipped: 'PR is closed' };
  if (pr.draft) return { skipped: 'PR is a draft' };
  verifyLockRepair({
    files: candidate.files,
    trustedLocks,
    ...(await repairEvidence(api, pr, head, allowedPaths)),
  });

  const source = await api(`/git/commits/${head}`);
  const tree = await api('/git/trees', {
    base_tree: source.tree.sha,
    tree: candidate.files.map(({ path, content }) => ({
      path,
      content,
      mode: '100644',
      type: 'blob',
    })),
  });
  if (tree.sha === source.tree.sha) return { skipped: 'No lock changes' };

  // Retry a failed CI dispatch without creating another repair commit.
  if (pr.head.sha !== head) {
    const current = await api(`/git/commits/${pr.head.sha}`);
    if (
      current.parents.length !== 1 ||
      current.parents[0].sha !== head ||
      current.tree.sha !== tree.sha ||
      current.message !== message
    ) {
      return { skipped: 'PR head changed' };
    }
  } else {
    const commit = await api('/git/commits', { message, tree: tree.sha, parents: [head] });
    const latest = await api(`/pulls/${number}`);
    requireDependabot(latest, repository);
    if (latest.draft) return { skipped: 'PR is a draft' };
    if (latest.state !== 'open' || latest.head.sha !== head || latest.head.ref !== pr.head.ref)
      return { skipped: 'PR head changed' };
    const branch = pr.head.ref.split('/').map(encodeURIComponent).join('/');
    // A concurrent descendant rejects this fast-forward; never force the branch.
    await api(`/git/refs/heads/${branch}`, { sha: commit.sha, force: false }, 'PATCH');
  }

  // GITHUB_TOKEN pushes do not reliably start unapproved PR workflows.
  await api('/actions/workflows/ci.yml/dispatches', { ref: pr.head.ref });
  return { published: true };
}

async function main() {
  const root = process.cwd();
  const [mode, output] = process.argv.slice(2);
  switch (mode) {
    case 'refresh':
      refreshLocks(root);
      console.log(
        'Solution NuGet locks refreshed; locked restore passed. Changes remain unstaged.',
      );
      break;
    case 'check':
      restore(root);
      break;
    case 'prepare': {
      assert(output, 'Choose a lock artifact path');
      const candidate = prepare(root, process.env.NUGET_PR_HEAD);
      mkdirSync(dirname(resolve(output)), { recursive: true });
      writeFileSync(output, JSON.stringify(candidate) + '\n');
      if (process.env.GITHUB_OUTPUT)
        appendFileSync(process.env.GITHUB_OUTPUT, `changed=${candidate.files.length > 0}\n`);
      break;
    }
    case 'publish': {
      const repository = process.env.GITHUB_REPOSITORY;
      assert(process.env.GH_TOKEN, 'Publishing requires a scoped GitHub token');
      assert(statSync(output).size <= 5 * 1024 * 1024, 'Artifact is too large');
      const allowedPaths = trackedLocks(root);
      const result = await publish(JSON.parse(readFileSync(output, 'utf8')), {
        repository,
        number: Number(process.env.NUGET_PR_NUMBER),
        head: process.env.NUGET_PR_HEAD,
        allowedPaths,
        // This job checks out the trusted base branch; its locks record known package hashes.
        trustedLocks: allowedPaths.map((path) => readFileSync(resolve(root, path), 'utf8')),
        api: async (path, body, method = body ? 'POST' : 'GET') => {
          const response = await fetch(`https://api.github.com/repos/${repository}${path}`, {
            method,
            headers: {
              Authorization: `Bearer ${process.env.GH_TOKEN}`,
              Accept: 'application/vnd.github+json',
              'Content-Type': 'application/json',
              'X-GitHub-Api-Version': '2022-11-28',
            },
            body: body ? JSON.stringify(body) : undefined,
          });
          assert(response.ok, `GitHub ${method} ${path} failed: ${response.status}`);
          return response.status === 204 ? undefined : response.json();
        },
      });
      console.log(JSON.stringify(result));
      break;
    }
    default:
      throw new Error('Use refresh, check, prepare <artifact>, or publish <artifact>');
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().catch((error) => {
    if (error.stdout) console.error(error.stdout.toString());
    if (error.stderr) console.error(error.stderr.toString());
    console.error(error.message);
    process.exitCode = 1;
  });
}
