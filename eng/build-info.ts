import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const repository = fileURLToPath(new URL('../', import.meta.url));

export function readProductVersion(xml: string): string {
  const prefix = xml.match(/<VersionPrefix>([^<]*)<\/VersionPrefix>/g);
  const suffix = xml.match(/<VersionSuffix(?:\s*\/>|>[^<]*<\/VersionSuffix>)/g);
  if (prefix?.length !== 1 || suffix?.length !== 1)
    throw new Error('Version.props must contain one VersionPrefix and one VersionSuffix.');

  const number = prefix[0].replace(/<\/?VersionPrefix>/g, '');
  const prerelease = /^<VersionSuffix\s*\/>$/.test(suffix[0])
    ? ''
    : suffix[0].replace(/<\/?VersionSuffix>/g, '');
  const identifiers = prerelease.split('.');
  if (
    !/^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$/.test(number) ||
    number.split('.').some((part) => Number(part) > 65534) ||
    (prerelease !== '' &&
      identifiers.some(
        (part) => !/^[\da-zA-Z-]+$/.test(part) || (/^\d+$/.test(part) && /^0\d/.test(part)),
      ))
  )
    throw new Error('Use a three-part version and an optional SemVer prerelease in Version.props.');

  return prerelease ? `${number}-${prerelease}` : number;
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

export function checkReleaseInputs(root = repository) {
  const info = readBuildInfo(root);
  const errors: string[] = [];
  if (!/^\d+\.\d+\.\d+(?:-rc\.[1-9]\d*)?$/.test(info.version))
    errors.push('Select a stable version or numbered rc in Version.props.');

  const status = execFileSync('git', ['status', '--porcelain=v1', '--untracked-files=normal'], {
    cwd: root,
    encoding: 'utf8',
    stdio: ['ignore', 'pipe', 'pipe'],
  });
  if (status.trim()) errors.push('Release inputs must be committed in a clean checkout.');
  if (errors.length) throw new Error(errors.join('\n'));
  return info;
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
  const args = process.argv.slice(2);
  if (args.length > 1 || (args.length === 1 && args[0] !== '--release'))
    throw new Error('Usage: node eng/build-info.ts [--release]');
  console.log(JSON.stringify(args[0] === '--release' ? checkReleaseInputs() : readBuildInfo()));
}
