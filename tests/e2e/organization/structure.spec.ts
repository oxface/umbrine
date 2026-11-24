import { expect, test } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen } from '../readiness';

test('a structure manager maintains units and locations and archives a definition', async ({
  page,
}, testInfo) => {
  test.slow();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/');
  await register(page, `structure-${Date.now()}`);
  const organization = 'Aster Studio';
  const slug = await createOrganization(page, organization);
  const organizationUrl = page.url();
  const structureTab = page.getByRole('tab', { name: 'Structure', exact: true });
  const addUnit = page.getByRole('button', { name: 'Add unit', exact: true });
  await structureTab.click();
  await expect(page.getByRole('tab', { name: 'Organizational units', exact: true })).toBeVisible();
  await expect(addUnit).toHaveCount(0);
  const session = await page.request.get('/api/session');
  await expect(session).toBeOK();
  const account: { user: { id: string }; csrfToken: string } = await session.json();
  await expect(
    await page.request.put(`/api/organizations/${slug}/business-grants/${account.user.id}`, {
      headers: { 'X-CSRF-TOKEN': account.csrfToken },
      data: { permission: 'organization.structure.manage', isGranted: true, expectedVersion: 0 },
    }),
  ).toBeOK();

  await page.reload();
  await expectScreen(
    page,
    organizationUrl,
    page.getByRole('heading', { name: organization, exact: true }),
  );
  await structureTab.click();
  await addUnit.click();
  const newUnit = page.getByRole('dialog', { name: 'Add unit', exact: true });
  const type = newUnit.getByRole('combobox', { name: 'Type', exact: true });
  await type.click();
  await chooseOption(type, page.getByRole('option', { name: 'Business unit', exact: true }));
  await newUnit.getByLabel('Name', { exact: true }).fill('Delivery');
  await newUnit.getByRole('button', { name: 'Save', exact: true }).click();
  await expectSaved(page);

  await addUnit.click();
  const parent = newUnit.getByRole('combobox', { name: 'Parent unit', exact: true });
  await parent.click();
  const deliveryLabel = 'Delivery (Business unit)';
  await chooseOption(parent, page.getByRole('option', { name: deliveryLabel, exact: true }));
  await newUnit.getByLabel('Name', { exact: true }).fill('Engineering');
  await page.screenshot({
    path: testInfo.outputPath('structure-department-editor.png'),
    animations: 'disabled',
  });
  await newUnit.getByRole('button', { name: 'Save', exact: true }).click();
  await expectSaved(page);

  const units = page.getByRole('table', { name: 'Organizational units', exact: true });
  const engineering = units.getByRole('row', { name: /Engineering/ });
  await expect(engineering.getByRole('cell', { name: deliveryLabel, exact: true })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('structure-organizational-units.png'),
    animations: 'disabled',
  });

  await units.getByRole('button', { name: 'Delivery', exact: true }).click();
  const delivery = page.getByRole('dialog', { name: 'Delivery', exact: true });
  await delivery.getByRole('button', { name: 'Archive', exact: true }).click();
  const deliveryArchive = page.getByRole('alertdialog', { name: 'Archive Delivery?', exact: true });
  await deliveryArchive.getByRole('button', { name: 'Archive', exact: true }).click();
  await expect(deliveryArchive.getByRole('alert')).toContainText('active child units');
  await deliveryArchive.getByRole('button', { name: 'Cancel', exact: true }).click();
  await delivery.getByRole('button', { name: 'Close', exact: true }).click();

  await engineering.getByRole('button', { name: 'Engineering', exact: true }).click();
  const edit = page.getByRole('dialog', { name: 'Engineering', exact: true });
  await edit.getByLabel('Name', { exact: true }).fill('Product Engineering');
  await edit.getByRole('button', { name: 'Save', exact: true }).click();
  await expectSaved(page);
  await expect(
    units.getByRole('button', { name: 'Product Engineering', exact: true }),
  ).toBeVisible();

  const locationsTab = page.getByRole('tab', { name: 'Locations', exact: true });
  await locationsTab.click();
  const addLocation = page.getByRole('button', { name: 'Add location', exact: true });
  await addLocation.click();
  const newLocation = page.getByRole('dialog', { name: 'Add location', exact: true });
  await newLocation.getByLabel('Name', { exact: true }).fill('North office');
  await newLocation.getByRole('button', { name: 'Save', exact: true }).click();
  await expectSaved(page);
  const locations = page.getByRole('table', { name: 'Locations', exact: true });
  await locations.getByRole('button', { name: 'North office', exact: true }).click();
  const north = page.getByRole('dialog', { name: 'North office', exact: true });
  await north.getByRole('button', { name: 'Archive', exact: true }).click();
  await page
    .getByRole('alertdialog', { name: 'Archive North office?', exact: true })
    .getByRole('button', { name: 'Archive', exact: true })
    .click();
  await expect(locations.getByRole('row', { name: /North office.*Archived/ })).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath('structure-location-archived.png'),
    animations: 'disabled',
  });

  await page.reload();
  await expectScreen(
    page,
    organizationUrl,
    page.getByRole('heading', { name: organization, exact: true }),
  );
  await structureTab.click();
  await locationsTab.click();
  await expect(locations.getByRole('row', { name: /North office.*Archived/ })).toBeVisible();
  await page.setViewportSize({ width: 390, height: 844 });
  await expectNoHorizontalOverflow(page);
  await page.screenshot({
    path: testInfo.outputPath('structure-location-mobile.png'),
    animations: 'disabled',
  });
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(page.getByText('Structure definition archived', { exact: true })).toBeVisible();
  await expect(page.getByText('Engineering → Product Engineering', { exact: true })).toBeVisible();
});
