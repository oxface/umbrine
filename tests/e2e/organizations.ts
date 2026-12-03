import { type Page } from '@playwright/test';
import { expectDestination } from './readiness';

/** Create through the UI and return its slug once the organization's details are present. */
export async function createOrganization(page: Page, name: string) {
  await page.getByLabel('Organization name', { exact: true }).fill(name);
  const origin = new URL(page.url()).origin.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  await page.getByRole('button', { name: 'Create organization', exact: true }).click();
  await expectDestination(
    page,
    new RegExp(`^${origin}/organizations/[^/?#]+$`),
    page.getByRole('heading', { name, exact: true }),
  );
  return new URL(page.url()).pathname.split('/').at(-1)!;
}
