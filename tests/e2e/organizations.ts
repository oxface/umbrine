import { type Page } from '@playwright/test';
import { expectScreen } from './readiness';

/** Create through the UI and return its slug only after the detail screen is ready. */
export async function createOrganization(page: Page, name: string) {
  await page.getByLabel('Organization name', { exact: true }).fill(name);
  const origin = new URL(page.url()).origin.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expectScreen(
    page,
    new RegExp(`^${origin}/organizations/[^/?#]+$`),
    page.getByRole('heading', { name, exact: true }),
  );
  return new URL(page.url()).pathname.split('/').at(-1)!;
}
