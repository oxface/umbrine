import { defineConfig, devices } from '@playwright/test';
import { organizationOrigin } from './tests/e2e/environment';

export default defineConfig({
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/verify-environment.ts',
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  retries: 0,
  maxFailures: process.env.CI ? 1 : 0,
  globalTimeout: process.env.CI ? 15 * 60_000 : undefined,
  reporter: process.env.CI
    ? [
        ['line'],
        ['github'],
        ['html', { open: 'never' }],
        ['json', { outputFile: 'test-results/results.json' }],
      ]
    : 'list',
  use: {
    baseURL: organizationOrigin,
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] },
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
