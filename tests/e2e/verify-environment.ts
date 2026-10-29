import { request } from '@playwright/test';
import { organizationOrigin, personnelOrigin, hiringOrigin } from './environment';

// Regression fixtures and writes belong exclusively to the disposable deterministic AppHost.
export default async function verifyEnvironment() {
  const client = await request.newContext({ ignoreHTTPSErrors: true });
  try {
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
}
