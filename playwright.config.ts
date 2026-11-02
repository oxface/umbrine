import { defineConfig, devices } from '@playwright/test';
import { organizationOrigin } from './tests/e2e/environment';

export default defineConfig({
  testDir: './tests/e2e',
  globalSetup: './tests/e2e/verify-environment.ts',
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: organizationOrigin,
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    launchOptions: { ignoreDefaultArgs: ['--hide-scrollbars'] },
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
