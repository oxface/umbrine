import '../git-fixture.mjs';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { readBuildInfo, readProductVersion } from './build-info.ts';

const repository = fileURLToPath(new URL('../../../', import.meta.url));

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
  for (const version of ['0.1.0-dev', '0.1.0-dev.1', '0.1.0', '0.2.3']) {
    const xml = `<Project><PropertyGroup><Version>${version}</Version></PropertyGroup></Project>`;
    const { Properties: actual } = JSON.parse(
      execFileSync(
        'dotnet',
        [
          'msbuild',
          'src/Umbrine.Server/Umbrine.Server.csproj',
          '-getProperty:Version,VersionPrefix,AssemblyVersion,FileVersion',
          `-property:Version=${version}`,
          '-nologo',
        ],
        { cwd: repository, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] },
      ),
    );
    assert.equal(readProductVersion(xml), actual.Version);
    assert.equal(actual.AssemblyVersion, '1.0.0.0');
    assert.equal(actual.FileVersion, `${version.split('-')[0]}.0`);
  }
});

void test('invalid or ambiguous product versions fail before portal artifacts are emitted', () => {
  const xml = '<Project><PropertyGroup><Version>0.1.0-dev.1</Version></PropertyGroup></Project>';
  for (const invalid of [
    xml.replace('0.1.0-dev.1', '01.1.0'),
    xml.replace('0.1.0-dev.1', '65535.1.0'),
    xml.replace('0.1.0-dev.1', '0.1.0-dev.01'),
    xml.replace('0.1.0-dev.1', '0.1.0-dev.1+replacement'),
    xml.replace('0.1.0-dev.1', '0.1.0-dev..1'),
    xml.replace('</PropertyGroup>', '<Version>0.2.0</Version></PropertyGroup>'),
  ])
    assert.throws(() => readProductVersion(invalid));
});
