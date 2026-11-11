import { defineConfig, devices } from '@playwright/test';
import { organizationOrigin } from './tests/e2e/environment';

export default defineConfig({
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/verify-environment.ts',
  timeout: 60_000,
  expect: { timeout: 5_000 },
  fullyParallel: false,
  workers: 1,
  forbidOnly: true,
  retries: 0,
  maxFailures: 1,
  globalTimeout: 15 * 60_000,
  reporter: [
    ['line'],
    ...(process.env.GITHUB_ACTIONS ? ([['github']] as const) : []),
    ['html', { open: 'never' }],
    ['json', { outputFile: 'test-results/results.json' }],
  ],
  use: {
    baseURL: organizationOrigin,
    ignoreHTTPSErrors: true,
    locale: 'en-US',
    timezoneId: 'UTC',
    colorScheme: 'light',
    trace: 'retain-on-failure',
    launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] },
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
