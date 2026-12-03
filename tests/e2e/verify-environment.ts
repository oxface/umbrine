import { request, type FullConfig } from '@playwright/test';
import {
  organizationOrigin,
  personnelOrigin,
  hiringOrigin,
  growthOrigin,
  employeeOrigin,
  projectsOrigin,
  operatorOrigin,
  servedPortals,
} from './environment';
import { recordBrowserEnvironment } from './browser-environment';
import { transitionTimeout } from './timeouts';

// Regression fixtures and writes belong exclusively to the disposable deterministic AppHost.
export default async function verifyEnvironment(config: FullConfig) {
  console.log('[e2e setup] Checking disposable environment markers');
  const client = await request.newContext({ timeout: transitionTimeout });
  try {
    for (const [portal, origin] of Object.entries({
      organization: organizationOrigin,
      personnel: personnelOrigin,
      hiring: hiringOrigin,
      growth: growthOrigin,
      employee: employeeOrigin,
      projects: projectsOrigin,
      operator: operatorOrigin,
    })) {
      if (!servedPortals.has(portal)) continue;
      console.log(`[e2e setup] Checking ${portal} environment marker`);
      const response = await client.get(`${origin}/api/development/browser-environment`);
      if (!response.ok()) throw new Error('E2E requires a development environment marker.');
      const marker = (await response.json()) as {
        profile: string;
        inference: string;
        host: string;
      };
      if (portal === 'operator' && marker.profile === 'e2e' && marker.host === 'operator') continue;
      if (portal === 'operator' || marker.profile !== 'e2e' || marker.inference !== 'deterministic')
        throw new Error(
          'Regression tests require disposable E2E data and deterministic inference.',
        );
    }
  } finally {
    await client.dispose();
  }
  console.log('[e2e setup] Disposable environment verified');
  await recordBrowserEnvironment(config);
}
