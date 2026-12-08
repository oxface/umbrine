import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const repository = fileURLToPath(new URL('../../../', import.meta.url));

export function readProductVersion(xml: string): string {
  const versions = [...xml.matchAll(/<Version>([^<]*)<\/Version>/g)];
  if (versions.length !== 1) throw new Error('Version.props must contain one Version.');

  const version = versions[0][1];
  const [, number, prerelease] =
    version.match(
      /^((?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*))(?:-([\da-zA-Z-]+(?:\.[\da-zA-Z-]+)*))?$/,
    ) ?? [];
  if (
    !number ||
    number.split('.').some((part) => Number(part) > 65534) ||
    prerelease?.split('.').some((identifier) => /^0\d+$/.test(identifier))
  )
    throw new Error('Use a three-part version and an optional SemVer prerelease in Version.props.');

  return version;
}

export function readBuildInfo(root = repository) {
  const version = readProductVersion(readFileSync(join(root, 'Version.props'), 'utf8'));
  const revision = execFileSync('git', ['rev-parse', '--verify', 'HEAD'], {
    cwd: root,
    encoding: 'utf8',
    stdio: ['ignore', 'pipe', 'pipe'],
  }).trim();
  if (!/^[a-f0-9]{40,64}$/.test(revision)) throw new Error('A Git source revision is required.');
  return { version, revision, informationalVersion: `${version}+${revision}` };
}

// Build-time metadata only; neither the shell nor application routes own release identity.
export function umbrineBuildInfo() {
  const info = readBuildInfo();
  return {
    name: 'umbrine-build-info',
    transformIndexHtml: () => [
      { tag: 'meta', attrs: { name: 'umbrine-version', content: info.version } },
      { tag: 'meta', attrs: { name: 'umbrine-revision', content: info.revision } },
    ],
    generateBundle(this: {
      emitFile: (file: { type: 'asset'; fileName: string; source: string }) => unknown;
    }) {
      this.emitFile({
        type: 'asset',
        fileName: 'build-info.json',
        source: JSON.stringify(info, null, 2) + '\n',
      });
    },
  };
}

if (process.argv[1] === import.meta.filename) {
  if (process.argv.length > 2) throw new Error('Usage: node eng/repository/build/build-info.ts');
  console.log(JSON.stringify(readBuildInfo()));
}
