import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { checkReleaseInputs, readBuildInfo, readProductVersion } from '../build-info.ts';

const repository = fileURLToPath(new URL('../../', import.meta.url));

void test('portal and native .NET artifacts use the same product version and source identity', () => {
  const expected = readBuildInfo();
  for (const project of [
    'src/Umbrine.Server/Umbrine.Server.csproj',
    'src/Umbrine.Operator/Umbrine.Operator.csproj',
    'src/Umbrine.Worker/Umbrine.Worker.csproj',
    'src/Umbrine.Migrator/Umbrine.Migrator.csproj',
  ]) {
    const { Properties: actual } = JSON.parse(
      execFileSync(
        'dotnet',
        [
          'msbuild',
          project,
          '-target:GetAssemblyAttributes',
          '-getProperty:Version,InformationalVersion,SourceRevisionId,AssemblyVersion,FileVersion',
          '-nologo',
          '-m:1',
        ],
        { cwd: repository, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] },
      ),
    );
    assert.equal(actual.Version, expected.version, project);
    assert.equal(actual.InformationalVersion, expected.informationalVersion, project);
    assert.equal(actual.SourceRevisionId, expected.revision, project);
    assert.equal(actual.AssemblyVersion, '1.0.0.0', project);
    assert.equal(actual.FileVersion, `${expected.version.split('-')[0]}.0`, project);
  }
});

void test('release versions round-trip through the portal reader and native SDK', () => {
  for (const suffix of ['dev', 'rc.1', '']) {
    const xml = `<Project><PropertyGroup><VersionPrefix>0.1.0</VersionPrefix><VersionSuffix>${suffix}</VersionSuffix></PropertyGroup></Project>`;
    const { Properties: actual } = JSON.parse(
      execFileSync(
        'dotnet',
        [
          'msbuild',
          'src/Umbrine.Server/Umbrine.Server.csproj',
          '-getProperty:Version,VersionPrefix,AssemblyVersion,FileVersion',
          '-property:VersionPrefix=0.1.0',
          `-property:VersionSuffix=${suffix}`,
          '-nologo',
        ],
        { cwd: repository, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] },
      ),
    );
    assert.equal(readProductVersion(xml), actual.Version);
    if (!suffix)
      assert.equal(
        readProductVersion(xml.replace('<VersionSuffix></VersionSuffix>', '<VersionSuffix />')),
        actual.Version,
      );
    assert.equal(actual.AssemblyVersion, '1.0.0.0');
    assert.equal(actual.FileVersion, '0.1.0.0');
  }
});

void test('invalid or ambiguous product versions fail before portal artifacts are emitted', () => {
  const xml =
    '<Project><PropertyGroup><VersionPrefix>0.1.0</VersionPrefix><VersionSuffix>rc.1</VersionSuffix></PropertyGroup></Project>';
  for (const invalid of [
    xml.replace(/<VersionPrefix>.*<\/VersionPrefix>/, '<VersionPrefix>01.1.0</VersionPrefix>'),
    xml.replace(/<VersionSuffix>.*<\/VersionSuffix>/, '<VersionSuffix>rc.01</VersionSuffix>'),
    xml.replace(
      /<VersionSuffix>.*<\/VersionSuffix>/,
      '<VersionSuffix>rc.1+replacement</VersionSuffix>',
    ),
    xml.replace('</PropertyGroup>', '<VersionPrefix>0.2.0</VersionPrefix></PropertyGroup>'),
  ])
    assert.throws(() => readProductVersion(invalid));
});

void test('release input checks require a committed candidate or stable product version', () => {
  const root = mkdtempSync(join(tmpdir(), 'umbrine-release-inputs-'));
  const git = (...args) =>
    execFileSync('git', args, { cwd: root, stdio: ['ignore', 'pipe', 'pipe'] });
  const commit = () => {
    git('add', '.');
    git(
      '-c',
      'user.name=Release test',
      '-c',
      'user.email=release@example.invalid',
      '-c',
      'commit.gpgsign=false',
      'commit',
      '--no-verify',
      '-m',
      'test: select release inputs',
    );
  };
  const version = (suffix) =>
    writeFileSync(
      join(root, 'Version.props'),
      `<Project><PropertyGroup><VersionPrefix>0.1.0</VersionPrefix><VersionSuffix>${suffix}</VersionSuffix></PropertyGroup></Project>`,
    );
  try {
    git('init', '--initial-branch=test/release-inputs');
    version('dev');
    commit();
    assert.throws(() => checkReleaseInputs(root), /Select a stable version or numbered rc/);

    version('rc.1');
    commit();
    assert.equal(checkReleaseInputs(root).version, '0.1.0-rc.1');
    writeFileSync(join(root, 'unfinished.txt'), 'not included in the source commit');
    assert.throws(() => checkReleaseInputs(root), /clean checkout/);
    rmSync(join(root, 'unfinished.txt'));

    version('');
    commit();
    assert.equal(checkReleaseInputs(root).version, '0.1.0');
  } finally {
    rmSync(root, { recursive: true, force: true });
  }
});
