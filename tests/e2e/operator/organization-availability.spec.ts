import { newAppContext, expect, test } from '../fixtures';
import { operatorOrigin } from '../environment';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { expectScreen } from '../readiness';
import { signInWorkforce } from '../workforce';

test('workforce suspends and restores organization access with retained audit history', async ({
  page,
  browser,
}, testInfo) => {
  test.slow();
  await page.goto('/');
  await register(page, `availability-owner-${Date.now()}`);
  const name = 'Northstar Studio';
  const slug = await createOrganization(page, name);
  await page.getByRole('link', { name: 'Your organizations', exact: false }).click();
  const other = await createOrganization(page, 'Fjord Studio');
  const customerUrl = `/api/organizations/${slug}`;
  const otherUrl = `/api/organizations/${other}`;
  await expect(await page.request.get(customerUrl)).toBeOK();

  const staff = await newAppContext(browser);
  try {
    const workforce = await staff.newPage();
    await signInWorkforce(workforce);
    await workforce.getByLabel('Search organizations', { exact: true }).fill(name);
    // Other journeys create organizations with the same name; the slug identifies this one.
    const row = workforce
      .getByRole('row')
      .filter({ has: workforce.getByRole('cell', { name: slug, exact: true }) });
    const link = row.getByRole('link', { name, exact: true });
    await expect(row.getByText('Active', { exact: true })).toBeVisible();
    await link.click();
    const availability = workforce.getByRole('tab', { name: 'Availability', exact: true });
    const detailPath = `${operatorOrigin}/organizations/${slug}`;
    await expectScreen(workforce, detailPath, availability);
    await availability.click();

    const availabilityPath = `${detailPath}?tab=availability`;
    const suspend = workforce.getByRole('button', { name: 'Suspend organization', exact: true });
    await expectScreen(workforce, availabilityPath, suspend);
    await suspend.click();

    const reason = 'Temporary access pause while the customer investigates a sign-in issue.';
    const suspension = workforce.getByRole('dialog', { name: 'Suspend organization', exact: true });
    const confirmation = suspension.getByRole('button', {
      name: 'Confirm suspension',
      exact: true,
    });
    await expect(confirmation).toBeDisabled();
    await suspension.getByRole('textbox', { name: 'Reason', exact: true }).fill(reason);
    await workforce.screenshot({
      animations: 'disabled',
      path: testInfo.outputPath('confirm-organization-suspension.png'),
    });
    await confirmation.click();
    await expect(suspension).toBeHidden();
    expect((await page.request.get(customerUrl)).status()).toBe(403);
    await expect(await page.request.get(otherUrl)).toBeOK();
    await expect(await page.request.get('/api/session')).toBeOK();

    await workforce.reload();
    const activate = workforce.getByRole('button', { name: 'Activate organization', exact: true });
    await expectScreen(workforce, availabilityPath, activate);
    const history = workforce.getByRole('region', { name: 'Availability history', exact: true });
    await expect(history.getByText(reason, { exact: true })).toBeVisible();
    await workforce.screenshot({
      animations: 'disabled',
      path: testInfo.outputPath('suspended-organization-history.png'),
    });

    await workforce.setViewportSize({ width: 390, height: 844 });
    await activate.click();
    const activation = workforce.getByRole('dialog', {
      name: 'Activate organization',
      exact: true,
    });
    await activation
      .getByRole('textbox', { name: 'Reason', exact: true })
      .fill('Customer approved restore.');
    await activation.getByRole('button', { name: 'Confirm activation', exact: true }).click();
    await expect(activation).toBeHidden();
    await expect(await page.request.get(customerUrl)).toBeOK();
    await workforce.reload();
    await expectScreen(workforce, availabilityPath, suspend);
    await expect(history.getByText('Customer approved restore.', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(workforce);
    await workforce.screenshot({
      animations: 'disabled',
      path: testInfo.outputPath('activated-organization-mobile.png'),
    });
  } finally {
    await staff.close();
  }
});
