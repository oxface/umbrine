import { request, type FullConfig } from '@playwright/test';
import { organizationOrigin, personnelOrigin, hiringOrigin, operatorOrigin } from './environment';
import { recordBrowserEnvironment } from './browser-environment';

// Regression fixtures and writes belong exclusively to the disposable deterministic AppHost.
export default async function verifyEnvironment(config: FullConfig) {
  const client = await request.newContext({ ignoreHTTPSErrors: true });
  try {
    const operatorResponse = await client.get(
      `${operatorOrigin}/api/development/browser-environment`,
    );
    const operatorMarker = (await operatorResponse.json()) as { profile: string; host: string };
    if (
      !operatorResponse.ok() ||
      operatorMarker.profile !== 'e2e' ||
      operatorMarker.host !== 'operator'
    )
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
  await recordBrowserEnvironment(config);
}
