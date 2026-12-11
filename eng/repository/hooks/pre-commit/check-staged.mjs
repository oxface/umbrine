import { spawnSync } from 'node:child_process';
import {
  cpSync,
  existsSync,
  mkdirSync,
  mkdtempSync,
  readdirSync,
  readFileSync,
  realpathSync,
  rmSync,
  symlinkSync,
} from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import ignore from 'ignore';

const toolsRoot = resolve(dirname(fileURLToPath(import.meta.url)), '../../../..');
// Git reads the hook's index through the inherited GIT_* variables. Tools run in the snapshot
// without them, so any Git call they make cannot target the repository being committed.
const toolEnv = Object.fromEntries(
  Object.entries(process.env).filter(([name]) => !name.startsWith('GIT_')),
);
function run(command, args, cwd, env = toolEnv) {
  const result = spawnSync(command, args, { cwd, env, encoding: 'utf8' });
  if (result.status !== 0 || result.error)
    throw new Error(result.stdout + result.stderr, { cause: result.error });
  return result.stdout;
}
const git = (args, cwd) => run('git', args, cwd, process.env);
const repository = git(['rev-parse', '--show-toplevel'], process.cwd()).trim();
const files = git(['diff', '--cached', '--name-only', '--diff-filter=ACMR', '-z'], repository)
  .split('\0')
  .filter(Boolean);
if (!files.length) process.exit(0);
const snapshot = mkdtempSync(join(tmpdir(), 'umbrine-staged-'));
try {
  // checkout-index without --index/--update only reads the real index; all writes go to scratch.
  git(['checkout-index', '--all', '--prefix', `${snapshot}/`], repository);
  // Overlay dependency entries: external packages stay installed, workspace links target staged sources.
  const directories = ['', 'orchestration/local'];
  for (const parent of ['apps', 'packages']) {
    if (!existsSync(join(toolsRoot, parent))) continue;
    for (const entry of readdirSync(join(toolsRoot, parent), { withFileTypes: true })) {
      if (entry.isDirectory()) directories.push(join(parent, entry.name));
    }
  }

  function linkEntry(installed, destination) {
    const target = realpathSync(installed);
    const workspacePath = relative(toolsRoot, target);
    const workspace =
      workspacePath.startsWith(`apps${sep}`) || workspacePath.startsWith(`packages${sep}`);
    symlinkSync(workspace ? join(snapshot, workspacePath) : target, destination, 'junction');
  }

  for (const directory of directories) {
    const installed = join(toolsRoot, directory, 'node_modules');
    if (!existsSync(installed)) continue;
    const destination = join(snapshot, directory, 'node_modules');
    mkdirSync(destination, { recursive: true });
    for (const entry of readdirSync(installed, { withFileTypes: true })) {
      if (entry.name.startsWith('@') && entry.isDirectory()) {
        mkdirSync(join(destination, entry.name), { recursive: true });
        for (const child of readdirSync(join(installed, entry.name)))
          linkEntry(join(installed, entry.name, child), join(destination, entry.name, child));
      } else linkEntry(join(installed, entry.name), join(destination, entry.name));
    }
  }
  // A newly installed policy can check an older staged snapshot before the policy is staged.
  // Tool manifests are excluded: the formatter version must come from the commit itself.
  for (const file of [
    '.prettierrc.json',
    '.prettierignore',
    '.oxlintrc.json',
    '.csharpierignore',
    '.markdownlint-cli2.jsonc',
    '.markdownlint.jsonc',
  ]) {
    const destination = join(snapshot, file);
    if (!existsSync(destination)) {
      mkdirSync(dirname(destination), { recursive: true });
      cpSync(join(toolsRoot, file), destination);
    }
  }
  const markdown = files.filter((file) => file.endsWith('.md'));
  // CSharpier bypasses ignore rules for explicit file arguments, so filter using staged policy.
  const csharpIgnore = ignore().add(readFileSync(join(snapshot, '.csharpierignore'), 'utf8'));
  const csharp = files.filter(
    (file) => /\.(?:cs|csproj|props|slnx)$/.test(file) && !csharpIgnore.ignores(file),
  );
  const javascript = files.filter((file) => /\.(?:js|mjs|ts|tsx)$/.test(file));
  const binary = (name) => join(toolsRoot, 'node_modules', '.bin', name);
  // Prettier skips explicit paths matched by the staged .prettierignore, like `prettier --check .`.
  console.log(run(binary('prettier'), ['--check', '--ignore-unknown', '--', ...files], snapshot));
  // Escaped glob paths keep the configured ignores; literal `:` paths would bypass them.
  if (markdown.length)
    console.log(
      run(
        binary('markdownlint-cli2'),
        ['--no-globs', ...markdown.map((file) => file.replace(/[\\()[\]{}*?!#|@+]/g, '\\$&'))],
        snapshot,
      ),
    );
  if (csharp.length) {
    // dotnet resolves `.config/dotnet-tools.json` or a legacy root `dotnet-tools.json`.
    // Without either, it could silently use a globally installed CSharpier instead.
    if (
      !['.config/dotnet-tools.json', 'dotnet-tools.json'].some((m) => existsSync(join(snapshot, m)))
    )
      throw new Error('No staged .NET tool manifest: stage .config/dotnet-tools.json to check C#.');
    console.log(
      run(
        'dotnet',
        [
          'csharpier',
          'check',
          '--ignore-path',
          join(snapshot, '.csharpierignore'),
          ...csharp.map((file) => join(snapshot, file)),
        ],
        snapshot,
      ),
    );
  }
  // A commit whose only script is ignored generated output must not fail for want of lintable files.
  if (javascript.length)
    console.log(
      run(
        binary('oxlint'),
        [
          '--config',
          '.oxlintrc.json',
          '--type-aware',
          '--deny-warnings',
          '--no-error-on-unmatched-pattern',
          ...javascript,
        ],
        snapshot,
      ),
    );
} finally {
  rmSync(snapshot, { recursive: true, force: true });
}
