import { readFileSync } from 'node:fs';
import type { components } from '../../../packages/api-client/src/generated/api';
import { organizationOrigin, personnelOrigin } from '../environment';
import { expect, newAppContext, test, type Locator, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { createOrganization } from '../organizations';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];
const peopleHeader = 'person_source_key_v1,display_name,contact_email\n';
const employmentHeader = 'person_source_key_v1,starts_on,verification_source\n';

async function loadPreview(panel: Locator, csv: string) {
  await panel.getByLabel('CSV file', { exact: true }).setInputFiles({
    name: 'migration-batch.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(csv),
  });
  await panel.getByRole('button', { name: 'Preview import', exact: true }).click();
  const table = panel.getByRole('table', { name: 'Import preview', exact: true });
  await expect(table).toBeVisible();
  return table;
}

test('Customer admins import 330 people, hand over a lost Apply and prepare pilot access', async ({
  page: founder,
  browser,
}) => {
  test.setTimeout(180_000);
  await founder.setViewportSize({ width: 1440, height: 1000 });
  await founder.goto('/');
  const username = `employment-import-${Date.now().toString(36)}`;
  await register(founder, username, `${username}@example.test`, { first: 'Nerith', last: 'Vale' });
  const slug = await createOrganization(founder, 'Orlith Vale Software');
  const organizationUrl = `${organizationOrigin}/organizations/${slug}`;
  const root = `/api/organizations/${slug}`;
  const personnel = `${root}/personnel/people`;
  const founderAccount = await session(founder);
  const founderHeaders = { 'X-CSRF-TOKEN': founderAccount.csrfToken };
  const denied = await founder.request.post(`${personnel}/baseline-import/employment/preview`, {
    headers: founderHeaders,
    data: { csv: employmentHeader },
  });
  expect(denied.status()).toBe(403);

  await grantBusinessPermissions(founder, organizationUrl, founderAccount.user.displayName, [
    'Manage people (includes viewing)',
  ]);

  const [, ...roster] = readFileSync(
    new URL('./fixtures/orlith-vale-people.csv', import.meta.url),
    {
      encoding: 'utf8',
    },
  )
    .trimEnd()
    .split('\n');
  const batches = [roster.slice(0, 200), roster.slice(200)];
  const peopleUrl = `${personnelOrigin}/organizations/${slug}/people`;
  const profiles = await openImport(founder, peopleUrl, 'Import people from CSV');
  for (const batch of batches) {
    const csv = peopleHeader + batch.join('\n') + '\n';
    const preview = await loadPreview(profiles, csv);
    await expect(preview.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(
      batch.length,
    );
    await profiles.getByRole('button', { name: 'Apply import', exact: true }).click();
    await expectSaved(profiles);
  }
  await profiles.getByRole('button', { name: 'Close', exact: true }).click();

  const title = 'Import verified employment from CSV';
  const panel = await openImport(founder, peopleUrl, title);
  const apply = panel.getByRole('button', { name: 'Apply import', exact: true });
  await expect(panel.getByRole('link', { name: 'Download CSV template' })).toHaveAttribute(
    'download',
    'umbrine-employment-v1.csv',
  );

  const [first, second] = batches.map(
    (batch) =>
      employmentHeader +
      batch.map((profile) => `${profile.split(',', 1)[0]},2025-01-15,PreviousHrSystem\n`).join(''),
  );
  const invalid = await loadPreview(panel, first.replace('ov-127,2025-01-15', 'ov-127,2099-01-15'));
  await expect(
    invalid.getByRole('row', { name: /ov-127/ }).getByText(/first day on or before today/),
  ).toBeVisible();
  await expect(apply).toBeDisabled();
  const corrected = await loadPreview(panel, first);
  await expect(corrected.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(200);
  await apply.click();
  await expectSaved(panel);

  const remaining = await loadPreview(panel, second);
  await expect(remaining.getByRole('cell', { name: 'Create', exact: true })).toHaveCount(130);
  await founder.route(
    '**/baseline-import/employment/apply',
    async (route) => {
      const saved = await route.fetch();
      expect(saved.ok()).toBeTruthy();
      await route.abort('failed');
    },
    { times: 1 },
  );
  await apply.click();
  await expect(panel.getByText('Preview the file again before applying.')).toBeVisible();

  const successor = await newAppContext(browser, {
    baseURL: organizationOrigin,
    viewport: { width: 1440, height: 1000 },
  });
  const pilot = await newAppContext(browser, { baseURL: organizationOrigin });
  try {
    const page = await successor.newPage();
    const account = await admit(founder, page, organizationUrl, username + '-successor');
    await openMembership(founder, organizationUrl);
    const member = founder.locator('.member').filter({ hasText: account.user.displayName });
    for (const label of [
      'Grant technical administration',
      'Grant business permission grant authority',
    ]) {
      const decision = founder.getByRole('alertdialog', {
        name: 'Change administrative authority?',
      });
      await member.getByRole('button', { name: label, exact: true }).click();
      await decision.getByRole('button', { name: label, exact: true }).click();
      await expect(decision).toBeHidden();
    }
    const headers = { 'X-CSRF-TOKEN': account.csrfToken };
    await grantBusinessPermissions(page, organizationUrl, account.user.displayName, [
      'Manage people (includes viewing)',
      'Link Personnel accounts',
      'Assign responsible HR',
      'Manage assigned offboarding',
      'Maintain offboarding presets',
    ]);

    const resumed = await openImport(page, peopleUrl, title);
    const replay = await loadPreview(resumed, second);
    await expect(replay.getByRole('cell', { name: 'Unchanged', exact: true })).toHaveCount(130);
    await expect(resumed.getByRole('button', { name: 'Apply import', exact: true })).toBeDisabled();
    await page.setViewportSize({ width: 390, height: 844 });
    await expect(resumed.getByText('Source key ov-201', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(page);
    await resumed.getByRole('button', { name: 'Close', exact: true }).click();
    await page.setViewportSize({ width: 1440, height: 1000 });

    const recordsResponse = await page.request.get(personnel);
    await expect(recordsResponse).toBeOK();
    const records: Schema['PersonSummary'][] = await recordsResponse.json();
    expect(records).toHaveLength(330);
    const target = records.find((record) => record.displayName === 'Mavan Pellin')!;
    const pilotPage = await pilot.newPage();
    const pilotAccount = await admit(page, pilotPage, organizationUrl, username + '-pilot');
    const targetPath = `${personnel}/${target.slug}`;
    await page.goto(`${peopleUrl}/${target.slug}`);
    await page.getByRole('tab', { name: 'Application account', exact: true }).click();
    const accountPanel = page.getByRole('region', { name: 'Application account', exact: true });
    const memberInput = accountPanel.getByRole('combobox', { name: 'Organization member' });
    await memberInput.fill(pilotAccount.user.displayName);
    await chooseOption(
      memberInput,
      page.getByRole('option').filter({ hasText: pilotAccount.user.displayName }),
    );
    await accountPanel.getByRole('button', { name: 'Link account', exact: true }).click();
    await page
      .getByRole('alertdialog', { name: 'Confirm account link', exact: true })
      .getByRole('button', { name: 'Link account', exact: true })
      .click();
    await expect(
      page.getByRole('status').filter({ hasText: 'Account association updated.' }),
    ).toBeVisible();
    expect((await pilotPage.request.get(targetPath)).status()).toBe(403);
    await grantBusinessPermissions(page, organizationUrl, pilotAccount.user.displayName, [
      'View people',
    ]);
    await expect(await pilotPage.request.get(targetPath)).toBeOK();
    const linked: Schema['PersonDetail'] = await (await page.request.get(targetPath)).json();
    expect(linked.linkedAccount?.userId).toBe(pilotAccount.user.id);
    const sample = records.find((record) => record.displayName === 'Torvan Pellin')!;
    const personUrl = `${personnel}/${sample.slug}`;
    const detailResponse = await page.request.get(personUrl);
    await expect(detailResponse).toBeOK();
    const detail: Schema['PersonDetail'] = await detailResponse.json();
    await expect(
      await page.request.post(`${root}/personnel/offboarding/presets`, {
        headers,
        data: {
          name: 'Migration departure',
          activities: [{ title: 'Return badge', workingDayOffset: 0, kind: 'External' }],
          expectedVersion: 0,
        } satisfies Schema['SaveChecklistPreset'],
      }),
    ).toBeOK();
    await expect(
      await page.request.put(`${personUrl}/responsible-hr`, {
        headers,
        data: { userId: account.user.id, isAssigned: true, expectedVersion: detail.version },
      }),
    ).toBeOK();
    const employmentUrl = `${peopleUrl}/${sample.slug}?tab=employment`;
    await page.goto(employmentUrl);
    const employment = page.getByRole('region', { name: 'Employment', exact: true });
    await expectScreen(page, employmentUrl, employment);
    await expect(employment.getByText('Previous HR system')).toBeVisible();
    await employment.getByRole('button', { name: 'Record employment end' }).click();
    const ending = page.getByRole('dialog', { name: 'Record employment end' });
    await ending.getByLabel('Last day of employment').fill('2025-02-14');
    const reason = ending.getByRole('combobox', { name: 'Departure reason' });
    await reason.fill('Resignation');
    await chooseOption(reason, page.getByRole('option', { name: 'Resignation', exact: true }));
    await ending.getByRole('button', { name: 'Save employment end' }).click();
    await expectSaved(employment);
    await employment.getByRole('button', { name: 'Open offboarding' }).click();
    await expect(
      page.getByText('Last day of employment · Feb 14, 2025', { exact: true }),
    ).toBeVisible();
    const preset = page.getByRole('combobox', { name: 'Preset', exact: true });
    await preset.fill('Migration departure');
    await chooseOption(
      preset,
      page.getByRole('option', { name: 'Migration departure', exact: true }),
    );
    await page.getByRole('button', { name: 'Create offboarding draft', exact: true }).click();
    const activities = page.getByRole('table', { name: 'Offboarding activities', exact: true });
    await expect(activities.getByRole('cell', { name: 'Return badge', exact: true })).toBeVisible();
  } finally {
    await Promise.all([successor.close(), pilot.close()]);
  }
});

async function session(page: Page): Promise<Schema['SessionResponse']> {
  const response = await page.request.get(`${organizationOrigin}/api/session`);
  await expect(response).toBeOK();
  return response.json();
}

async function openMembership(page: Page, organizationUrl: string) {
  await page.goto(organizationUrl);
  await page.getByRole('tab', { name: 'Membership', exact: true }).click();
}

async function admit(
  administrator: Page,
  invited: Page,
  organizationUrl: string,
  username: string,
) {
  const email = username + '@example.test';
  await openMembership(administrator, organizationUrl);
  await administrator.getByLabel('Recipient email').fill(email);
  await administrator.getByRole('button', { name: 'Send invitation', exact: true }).click();
  const invitation = administrator.getByLabel('Invitation link', { exact: true });
  await expect(invitation).toBeVisible();
  await invited.goto(await invitation.inputValue());
  await register(invited, username, email);
  await invited.getByRole('button', { name: 'Accept invitation', exact: true }).click();
  await expect(invited.getByRole('link', { name: 'Open organization', exact: true })).toBeVisible();
  return session(invited);
}

async function grantBusinessPermissions(
  administrator: Page,
  organizationUrl: string,
  memberName: string,
  permissions: string[],
) {
  await administrator.goto(organizationUrl);
  await administrator.getByRole('tab', { name: 'Permissions', exact: true }).click();
  await administrator.getByRole('tab', { name: 'Direct grants', exact: true }).click();
  for (const permission of permissions) {
    const grant = administrator.getByRole('checkbox', {
      name: `${permission} for ${memberName}`,
      exact: true,
    });
    await grant.check();
    await expect(grant).toBeEnabled();
  }
}

async function openImport(page: Page, url: string, title: string) {
  await page.goto(url);
  const trigger = page.getByRole('button', { name: 'Import CSV', exact: true });
  const menu = page.getByRole('menu');
  await expectScreen(page, url, trigger);
  await openPopup(trigger, menu);
  await menu.getByRole('menuitem', { name: title, exact: true }).click();
  return page.getByRole('dialog', { name: title, exact: true });
}
