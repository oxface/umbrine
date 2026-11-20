import { join } from 'node:path';
import { defineConfig, devices } from '@playwright/test';
import { organizationOrigin } from './tests/e2e/environment';
import { transitionTimeout } from './tests/e2e/timeouts';

const artifacts = process.env.UMBRINE_E2E_REPORT_DIR ?? '.';

export default defineConfig({
  outputDir: join(artifacts, 'test-results'),
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/verify-environment.ts',
  timeout: 60_000,
  expect: { timeout: transitionTimeout },
  fullyParallel: false,
  workers: 1,
  forbidOnly: true,
  retries: 0,
  maxFailures: 1,
  globalTimeout: 30 * 60_000,
  reporter: [
    ['line'],
    ...(process.env.GITHUB_ACTIONS ? ([['github']] as const) : []),
    ['html', { open: 'never', outputFolder: join(artifacts, 'playwright-report') }],
    ['json', { outputFile: join(artifacts, 'test-results', 'results.json') }],
  ],
  use: {
    actionTimeout: transitionTimeout,
    navigationTimeout: transitionTimeout,
    baseURL: organizationOrigin,

    locale: 'en-US',
    timezoneId: 'UTC',
    colorScheme: 'light',
    trace: 'retain-on-failure',
    launchOptions: {
      ignoreDefaultArgs: ['--hide-scrollbars'],
      slowMo: process.env.UMBRINE_E2E_RECORD_VIDEO === '1' ? 350 : 0,
    },
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
