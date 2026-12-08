import { request, type FullConfig } from '@playwright/test';
import { mkdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { readBuildInfo } from '../../eng/repository/build/build-info';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  employeeOrigin,
  projectsOrigin,
  helpOrigin,
  operatorOrigin,
  servedPortals,
} from './environment';
import { recordBrowserEnvironment } from './browser-environment';
import { transitionTimeout } from './timeouts';

// Regression fixtures and writes belong exclusively to the disposable deterministic AppHost.
export default async function verifyEnvironment(config: FullConfig) {
  console.log('[e2e setup] Checking disposable environment markers');
  const reportDirectory = config.projects[0]!.outputDir;
  const results: {
    portal: string;
    phase: string;
    elapsedMs: number;
    passed: boolean;
    httpStatus?: number;
    observation?: string;
  }[] = [];
  let client: Awaited<ReturnType<typeof request.newContext>> | undefined;
  try {
    const build = readCheckoutBuild();
    client = await request.newContext({ timeout: transitionTimeout });
    for (const [portal, origin] of Object.entries({
      organization: organizationOrigin,
      personnel: personnelOrigin,
      hiring: hiringOrigin,
      growth: growthOrigin,
      employee: employeeOrigin,
      projects: projectsOrigin,
      operator: operatorOrigin,
      help: helpOrigin,
    })) {
      if (!servedPortals.has(portal)) continue;
      if (portal !== 'help') {
        await check(
          portal,
          'environment marker',
          `${origin}/api/development/browser-environment`,
          (marker) =>
            marker?.profile === 'e2e' &&
            (portal === 'operator'
              ? marker.host === 'operator'
              : marker.inference === 'deterministic')
              ? undefined
              : 'Expected the disposable E2E host and deterministic customer inference.',
        );
      }

      await check(portal, 'built asset identity', `${origin}/build-info.json`, (actual) =>
        actual?.revision === build.revision && actual.version === build.version
          ? undefined
          : 'Expected the checkout version and revision.',
      );
    }
  } finally {
    try {
      await mkdir(reportDirectory, { recursive: true });
      await writeFile(join(reportDirectory, 'portal-setup.json'), JSON.stringify(results, null, 2));
    } finally {
      await client?.dispose();
    }
  }
  console.log('[e2e setup] Disposable environment verified');
  await recordBrowserEnvironment(config);

  function readCheckoutBuild() {
    const started = performance.now();
    try {
      return readBuildInfo();
    } catch (cause) {
      results.push({
        portal: 'runner',
        phase: 'checkout build identity',
        elapsedMs: Math.round(performance.now() - started),
        passed: false,
        observation: 'Could not read the checkout version and revision.',
      });
      throw cause;
    }
  }

  async function check(
    portal: string,
    phase: string,
    url: string,
    validate: (value: Record<string, unknown> | null) => string | undefined,
  ) {
    console.log(`[e2e setup] ${portal}: ${phase}`);
    const started = performance.now();
    let httpStatus: number | undefined;
    let observation: string | undefined;
    try {
      const response = await client!.get(url);
      httpStatus = response.status();
      observation = response.ok()
        ? validate((await response.json()) as Record<string, unknown> | null)
        : `HTTP ${httpStatus}.`;
    } catch (cause) {
      observation =
        cause instanceof SyntaxError
          ? 'Response was not JSON.'
          : cause instanceof Error && cause.name === 'TimeoutError'
            ? 'HTTPS request timed out.'
            : 'HTTPS request failed.';
    }
    results.push({
      portal,
      phase,
      elapsedMs: Math.round(performance.now() - started),
      passed: observation === undefined,
      httpStatus,
      observation,
    });
    if (observation) throw new Error(`[e2e setup] ${portal}: ${phase}: ${observation}`);
  }
}
