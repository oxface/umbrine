import { request, type FullConfig } from '@playwright/test';
import { organizationOrigin, personnelOrigin, hiringOrigin, operatorOrigin } from './environment';
import { recordBrowserEnvironment } from './browser-environment';
import { transitionTimeout } from './timeouts';

// Regression fixtures and writes belong exclusively to the disposable deterministic AppHost.
export default async function verifyEnvironment(config: FullConfig) {
  console.log('[e2e setup] Checking disposable environment markers');
  const client = await request.newContext({ ignoreHTTPSErrors: true, timeout: transitionTimeout });
  try {
    const operatorResponse = await client.get(
      `${operatorOrigin}/api/development/browser-environment`,
    );
    if (!operatorResponse.ok()) throw new Error('Operator environment marker is unavailable.');
    const operatorMarker = (await operatorResponse.json()) as { profile: string; host: string };
    if (operatorMarker.profile !== 'e2e' || operatorMarker.host !== 'operator')
      throw new Error('Workforce tests require the isolated Operator host.');
    for (const origin of [organizationOrigin, personnelOrigin, hiringOrigin]) {
      const response = await client.get(`${origin}/api/development/browser-environment`);
      if (!response.ok()) throw new Error('E2E requires a development environment marker.');
      const marker = (await response.json()) as { profile: string; inference: string };
      if (marker.profile !== 'e2e' || marker.inference !== 'deterministic')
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
