import { createOrganization } from '../organizations';
import { deferred, expectAddress, expectSaved, expectScreen } from '../readiness';
import { expect, test } from '../fixtures';
import { mkdir } from 'node:fs/promises';
import { hiringOrigin } from '../environment';
import { register } from '../identity';
import { fundOrganization } from '../workforce';
import type { components } from '../../../packages/api-client/src/generated/api';
type Opening = components['schemas']['OpeningDetail'];
type Candidate = components['schemas']['CandidateDetail'];
type Consideration = components['schemas']['ConsiderationDetail'];
type Brief = components['schemas']['CandidateBriefDetail'];
type Criterion = components['schemas']['CriterionDetail'];
type Conversation = components['schemas']['CandidateBriefConversation'];
test('Candidate context and brief support manual authoring, native refinement, history and mobile review', async ({
  page,
  context,
  browser,
}) => {
  test.setTimeout(360000);
  await mkdir('.artifacts/hiring/candidates', { recursive: true });
  const stamp = Date.now();
  const username = `candidate-owner-${stamp}`;
  const slug = await test.step('Register customer and provision organization', async () => {
    await page.goto('/');
    await register(page, username);
    return createOrganization(page, `Candidates ${stamp}`);
  });
  await test.step('Assign Hiring access', async () => {
    await page.getByRole('tab', { name: 'Permissions', exact: true }).click();
    await page.getByRole('button', { name: 'New role', exact: true }).click();
    const role = page.getByRole('dialog', { name: 'New role', exact: true });
    await role.getByLabel('Role name', { exact: true }).fill('Candidate author');
    for (const permission of [
      'Maintain Hiring criteria (includes publishing)',
      'View Hiring opening types',
      'Maintain Hiring openings',
      'Maintain Hiring candidate profiles',
      'Maintain accessible Hiring considerations',
    ])
      await role.getByRole('checkbox', { name: permission, exact: true }).check();
    await role.getByRole('button', { name: 'Save role', exact: true }).click();
    const details = page.getByRole('region', { name: 'Role details', exact: true });
    await details
      .getByRole('combobox', { name: 'Organization member', exact: true })
      .fill(username);
    await page.getByRole('option', { name: new RegExp(username) }).click();
    await details.getByRole('button', { name: 'Assign role', exact: true }).click();
    await expect(details.getByRole('status')).toContainText('Role membership updated.');
  });
  await test.step('Provision disposable inference allowance', () =>
    fundOrganization(browser, slug));
  const hiring = await context.newPage();
  await test.step('Open the Hiring portal', () =>
    hiring.goto(`${hiringOrigin}/organizations/${slug}/openings`));
  await expectScreen(
    hiring,
    `${hiringOrigin}/organizations/${slug}/openings`,
    hiring.getByRole('button', { name: 'New opening', exact: true }),
  );
  const session = (await (await hiring.request.get(`${hiringOrigin}/api/session`)).json()) as {
    csrfToken: string;
  };
  const headers = { 'X-CSRF-TOKEN': session.csrfToken };
  const root = `${hiringOrigin}/api/organizations/${slug}/hiring`;
  let criterion = (await (
    await hiring.request.post(`${root}/criteria`, { headers })
  ).json()) as Criterion;
  criterion = (await (
    await hiring.request.put(`${root}/criteria/${criterion.slug}/draft`, {
      headers,
      data: {
        expectedVersion: criterion.version,
        context: '',
        content: {
          ...criterion.draft!.content,
          name: 'Backend engineering',
          description: 'Design reliable APIs.',
        },
      },
    })
  ).json()) as Criterion;
  let opening = (await (
    await hiring.request.post(`${root}/openings`, { headers })
  ).json()) as Opening;
  opening = (await (
    await hiring.request.put(`${root}/openings/${opening.slug}/draft`, {
      headers,
      data: {
        expectedVersion: opening.version,
        expectedSourceVersion: opening.sourceVersion,
        content: {
          ...opening.draft,
          name: 'Backend engineer',
          additionalCriteria: [{ criterionSlug: criterion.slug, revision: 1 }],
          requirements: [
            {
              criterionSlug: criterion.slug,
              targetLevelKey: null,
              priority: 'High',
              assessmentNotes: 'Explore failure recovery.',
              isExcluded: false,
            },
          ],
        },
      },
    })
  ).json()) as Opening;
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/candidates`);
  await hiring.getByRole('button', { name: 'New candidate', exact: true }).click();
  await hiring.getByLabel('Candidate name', { exact: true }).fill('Morgan Rivera');
  await hiring.getByLabel('Contact email', { exact: true }).fill('morgan@example.test');
  await hiring.getByLabel('External recruiting reference', { exact: true }).fill('ATS-42');
  const candidateSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  const getCandidate = async () =>
    (await (await hiring.request.get(`${root}/candidates/${candidateSlug}`)).json()) as Candidate;
  await expect.poll(async () => (await getCandidate()).profile.externalReference).toBe('ATS-42');
  const cv =
    'I have two years building .NET HTTP APIs. I have not described failure recovery work yet.';
  await hiring.getByRole('tab', { name: 'CV and general notes', exact: true }).click();
  await hiring.getByRole('textbox', { name: 'CV text', exact: true }).fill(cv);
  await hiring
    .getByLabel('Candidate background notes', { exact: true })
    .fill('Reusable recruiter background.');
  await expect
    .poll(async () => (await getCandidate()).sources.backgroundNotes)
    .toBe('Reusable recruiter background.');
  const cvControls = hiring.getByRole('group', {
    name: 'CV text display and formatting',
    exact: true,
  });
  await cvControls.getByRole('button', { name: 'Format with AI', exact: true }).click();
  const formatting = hiring.getByRole('dialog', { name: 'Format CV text', exact: true });
  await formatting.getByRole('button', { name: 'Format text', exact: true }).click();
  await expect(
    formatting.getByRole('button', { name: 'Apply formatting', exact: true }),
  ).toBeEnabled();
  expect((await getCandidate()).sources.cvText).toBe(cv);
  await formatting
    .getByLabel('Formatting instructions (optional)', { exact: true })
    .fill('Keep all detail; use headings.');
  await formatting.getByRole('button', { name: 'Refine formatting', exact: true }).click();
  await expect(
    formatting.getByRole('heading', { name: 'Formatted source', exact: true }),
  ).toBeVisible();
  await formatting.getByRole('button', { name: 'Apply formatting', exact: true }).click();
  let formattedCv = `## Formatted source\n\n${cv}`;
  await expect.poll(async () => (await getCandidate()).sources.cvText).toBe(formattedCv);
  await cvControls.getByRole('button', { name: 'Preview', exact: true }).click();
  await expect(
    hiring
      .getByRole('region', { name: 'CV text preview', exact: true })
      .getByRole('heading', { name: 'Formatted source', exact: true }),
  ).toBeVisible();

  // Another editor can change the source while a formatting proposal is under review.
  await cvControls.getByRole('button', { name: 'Format with AI', exact: true }).click();
  await formatting.getByRole('button', { name: 'Format text', exact: true }).click();
  await expect(
    formatting.getByRole('button', { name: 'Apply formatting', exact: true }),
  ).toBeEnabled();
  const beforeChange = await getCandidate();
  formattedCv += '\n\nRecruiter added a newer source note.';
  const changed = await hiring.request.put(`${root}/candidates/${candidateSlug}/sources`, {
    headers,
    data: {
      sources: { ...beforeChange.sources, cvText: formattedCv },
      expectedVersion: beforeChange.version,
    },
  });
  expect(changed.ok()).toBe(true);
  await expect(formatting.getByRole('status')).toContainText('The field changed', {
    timeout: 20000,
  });
  await expect(
    formatting.getByRole('button', { name: 'Apply formatting', exact: true }),
  ).toBeDisabled();
  await formatting.getByRole('button', { name: 'Discard formatting', exact: true }).click();
  expect((await getCandidate()).sources.cvText).toBe(formattedCv);
  await expect.poll(async () => (await getCandidate()).sources.cvText).toBe(formattedCv);
  await expectSaved(hiring.getByRole('tabpanel', { name: 'CV and general notes', exact: true }));
  await hiring.getByRole('tab', { name: 'Openings', exact: true }).click();
  await hiring
    .getByRole('combobox', { name: 'Find an Opening', exact: true })
    .fill('Backend engineer');
  await hiring.getByRole('option', { name: 'Backend engineer', exact: true }).click();
  // The current record is settled; hold the scripts requested by the next navigation.
  const previous = new URL(hiring.url());
  const previousRoute = previous.pathname + previous.search;
  const main = hiring.getByRole('main');
  await expect(main).toHaveAttribute('data-route', previousRoute);
  await expect(main).toHaveAttribute('data-route-state', 'settled');
  const releaseRoute = deferred();
  let moduleRequested = false;
  const hiringApp = new URL(hiringOrigin).origin;
  const script = (url: URL) => url.origin === hiringApp && url.pathname.endsWith('.js');
  await hiring.route(script, async (route) => {
    if (route.request().resourceType() !== 'script') return route.fallback();
    moduleRequested = true;
    await releaseRoute.promise;
    await route.continue();
  });
  try {
    await hiring.getByRole('button', { name: 'Add to Opening', exact: true }).click();
    await expectAddress(hiring, /\/considerations\/case-/);
    await expect.poll(() => moduleRequested).toBe(true);
    await expect(main).toHaveAttribute('aria-busy', 'true');
    await expect(main).toHaveAttribute('data-route-state', 'pending');
    await expect(main).toHaveAttribute('data-route', previousRoute);
    await expect(hiring.getByRole('status', { name: 'Activity', exact: true })).toHaveAttribute(
      'data-state',
      'loading',
    );
  } finally {
    releaseRoute.resolve();
  }
  await expectScreen(
    hiring,
    /\/considerations\/case-/,
    hiring.getByRole('tab', { name: 'Candidate context', exact: true }),
  );
  await hiring.unroute(script);
  const caseSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  const endpoint = `${root}/considerations/${caseSlug}`;
  const getCase = async () => (await (await hiring.request.get(endpoint)).json()) as Consideration;
  const getBrief = async () =>
    (await (await hiring.request.get(`${endpoint}/brief`)).json()) as Brief;
  await expect(hiring.getByRole('link', { name: /Open Opening: Backend engineer/ })).toBeVisible();
  await expect(hiring.getByRole('region', { name: 'CV text', exact: true })).toContainText(
    'Recruiter added a newer source note.',
  );
  await hiring
    .getByLabel('Screening notes', { exact: true })
    .fill('Ask for concrete recovery examples.');
  await expect
    .poll(async () => (await getCase()).context.screeningNotes)
    .toBe('Ask for concrete recovery examples.');
  const background = hiring.getByRole('region', {
    name: 'Candidate background notes',
    exact: true,
  });
  await expect(background).toContainText('Not included in brief context');
  expect((await getCase()).context.backgroundNotes).toBe('');
  await hiring.route('**/background-source', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 400));
    await route.continue();
  });
  await background
    .getByRole('checkbox', {
      name: 'Use candidate background notes in this Opening’s brief',
      exact: true,
    })
    .check();
  await hiring
    .getByLabel('Screening notes', { exact: true })
    .fill('Ask for concrete recovery examples; preserve this newer edit.');
  await expect
    .poll(async () => (await getCase()).context.backgroundNotes)
    .toBe('Reusable recruiter background.');
  await expect
    .poll(async () => (await getCase()).context.screeningNotes)
    .toBe('Ask for concrete recovery examples; preserve this newer edit.');
  await hiring
    .getByLabel('Screening notes', { exact: true })
    .fill('Ask for concrete recovery examples.');
  await expect
    .poll(async () => (await getCase()).context.screeningNotes)
    .toBe('Ask for concrete recovery examples.');
  await hiring.unroute('**/background-source');

  await background
    .getByRole('checkbox', {
      name: 'Use candidate background notes in this Opening’s brief',
      exact: true,
    })
    .uncheck();
  await expect.poll(async () => (await getCase()).context.backgroundNotes).toBe('');
  await background
    .getByRole('checkbox', {
      name: 'Use candidate background notes in this Opening’s brief',
      exact: true,
    })
    .check();
  await expect
    .poll(async () => (await getCase()).context.backgroundNotes)
    .toBe('Reusable recruiter background.');
  await hiring.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
  const assistant = hiring.getByRole('region', { name: 'Drafting assistant', exact: true });
  const layout = hiring.getByRole('group', { name: 'Authoring layout', exact: true });
  await layout.getByRole('button', { name: 'Assistant', exact: true }).click();
  await expect(hiring.getByLabel('Preparation summary', { exact: true })).toBeHidden();
  await expect(assistant).toBeVisible();
  await assistant
    .getByLabel('Additional instructions (optional)', { exact: true })
    .fill('Keep the source attribution.');
  await layout.getByRole('button', { name: 'Candidate brief', exact: true }).click();
  await expect(assistant).toBeHidden();
  await layout.getByRole('button', { name: 'Split view', exact: true }).click();
  await expect(hiring.getByLabel('Preparation summary', { exact: true })).toBeVisible();
  await expect(
    assistant.getByLabel('Additional instructions (optional)', { exact: true }),
  ).toHaveValue('Keep the source attribution.');
  await assistant.getByLabel('Additional instructions (optional)', { exact: true }).fill('');
  await assistant.getByRole('button', { name: 'Draft with AI', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await expect(
    assistant.getByRole('button', { name: 'View this proposal', exact: true }),
  ).toHaveCount(0);
  const proposedWarnings = assistant.getByRole('region', { name: 'Source warnings', exact: true });
  await expect(
    proposedWarnings.getByRole('cell', { name: 'Missing evidence', exact: true }),
  ).toBeVisible();
  await expect(proposedWarnings.getByRole('cell', { name: 'High', exact: true })).toBeVisible();
  await proposedWarnings.getByRole('button', { name: 'CV text', exact: true }).click();
  const source = hiring.getByRole('dialog', { name: 'CV text', exact: true });
  await expect(source).toContainText('Recruiter added a newer source note.');
  await source.getByRole('button', { name: 'Close', exact: true }).click();
  await proposedWarnings
    .getByRole('button', { name: 'Candidate background notes', exact: true })
    .click();
  const backgroundSource = hiring.getByRole('dialog', {
    name: 'Candidate background notes',
    exact: true,
  });
  await expect(backgroundSource).toContainText('Reusable recruiter background.');
  await backgroundSource.getByRole('button', { name: 'Close', exact: true }).click();

  expect((await getBrief()).content.summary).toBe('');
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
  await layout.getByRole('button', { name: 'Split view', exact: true }).click();
  await expect(
    assistant.getByRole('button', { name: 'Apply proposal', exact: true }),
  ).toBeEnabled();
  await expect(
    assistant.getByRole('button', { name: 'View this proposal', exact: true }),
  ).toHaveCount(0);
  await assistant
    .getByLabel('Instructions', { exact: true })
    .fill('Keep the uncertainty and add a discussion reminder.');
  await assistant.getByRole('button', { name: 'Refine proposal', exact: true }).click();
  await expect
    .poll(
      async () =>
        (
          (await (
            await hiring.request.get(`${endpoint}/brief/conversation`)
          ).json()) as Conversation
        ).messages.filter((message) => message.role === 'user').length,
    )
    .toBe(2);
  await expect(
    assistant.getByRole('button', { name: 'View this proposal', exact: true }),
  ).toHaveCount(1);
  await assistant.getByRole('button', { name: 'Apply proposal', exact: true }).click();
  await expect.poll(async () => (await getBrief()).content.summary).toContain('discussion');
  const previousProposals = assistant.getByRole('button', {
    name: 'View this proposal',
    exact: true,
  });
  await expect(previousProposals).toHaveCount(2);
  await previousProposals.first().click();
  await expect(
    assistant.getByText(
      'Source claims are unverified preparation context; confirm relevant experience in the interview.',
      { exact: true },
    ),
  ).toBeVisible();
  await previousProposals.first().click();
  const definition = hiring.getByRole('region', {
    name: 'Candidate brief definition',
    exact: true,
  });
  const warningSummary = definition.getByRole('region', { name: 'Source warnings', exact: true });
  await warningSummary.getByRole('button', { name: 'Backend engineering', exact: true }).click();
  const warningEditor = hiring
    .getByRole('dialog', { name: 'Backend engineering', exact: true })
    .getByRole('region', {
      name: 'Edit source warnings',
      exact: true,
    });
  await warningEditor.getByRole('button', { name: 'Source warning 1', exact: true }).click();
  await warningEditor
    .getByLabel('Issue to clarify', { exact: true })
    .fill('My warning: clarify recovery testing.');
  await expect
    .poll(async () => (await getBrief()).content.findings[0].warnings[0].message)
    .toBe('My warning: clarify recovery testing.');
  await warningEditor.getByRole('button', { name: 'Add warning', exact: true }).click();
  const secondWarning = warningEditor.getByRole('group', { name: 'Source warning 2', exact: true });
  await secondWarning
    .getByLabel('Issue to clarify', { exact: true })
    .fill('My warning: request a concrete screening example.');
  await secondWarning.getByRole('checkbox', { name: 'Screening notes', exact: true }).check();
  await expect.poll(async () => (await getBrief()).content.findings[0].warnings.length).toBe(2);
  await warningEditor
    .getByRole('group', { name: 'Source warning 1', exact: true })
    .getByRole('button', { name: 'Remove warning', exact: true })
    .click();
  await expect
    .poll(async () =>
      (await getBrief()).content.findings[0].warnings.map((warning) => warning.message),
    )
    .toEqual(['My warning: request a concrete screening example.']);
  await hiring.reload();
  await hiring.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
  await expect(
    warningSummary.getByRole('cell', { name: 'My warning: request a concrete screening example.' }),
  ).toBeVisible();
  expect((await getCase()).context.cvText).toBe(formattedCv);
  await hiring
    .getByLabel('Preparation summary', { exact: true })
    .fill('My reviewed preparation summary.');
  await expect
    .poll(async () => (await getBrief()).content.summary)
    .toBe('My reviewed preparation summary.');
  await hiring.screenshot({
    path: '.artifacts/hiring/candidates/desktop-brief.png',
    fullPage: true,
  });
  await hiring.getByRole('tab', { name: 'History', exact: true }).click();
  await expect(
    hiring.getByRole('heading', { name: 'Candidate brief proposal applied', exact: true }),
  ).toBeVisible();
  await expect(
    hiring
      .getByRole('region', { name: 'History', exact: true })
      .getByText('My warning: request a concrete screening example.')
      .first(),
  ).toBeVisible();
  await hiring.setViewportSize({ width: 390, height: 844 });
  await hiring.getByRole('tab', { name: 'Candidate brief', exact: true }).click();
  await expect(hiring.getByLabel('Preparation summary', { exact: true })).toHaveValue(
    'My reviewed preparation summary.',
  );
  await hiring.screenshot({
    path: '.artifacts/hiring/candidates/mobile-warnings.png',
    fullPage: true,
  });
  await hiring
    .getByRole('group', { name: 'Authoring workspace', exact: true })
    .getByRole('button', { name: 'Assistant', exact: true })
    .click();
  await expect(assistant).toBeVisible();
  await hiring.screenshot({
    path: '.artifacts/hiring/candidates/mobile-brief.png',
    fullPage: true,
  });
  await hiring
    .getByRole('group', { name: 'Authoring workspace', exact: true })
    .getByRole('button', { name: 'Candidate brief', exact: true })
    .click();
  await hiring.getByRole('button', { name: 'More actions', exact: true }).click();
  await hiring.getByRole('menuitem', { name: 'Archive', exact: true }).click();
  await hiring
    .getByRole('alertdialog')
    .getByRole('button', { name: 'Archive', exact: true })
    .click();
  await expect.poll(async () => (await getCase()).isArchived).toBe(true);
  await hiring.getByRole('button', { name: 'More actions', exact: true }).click();
  await hiring.getByRole('menuitem', { name: 'Restore', exact: true }).click();
  await hiring
    .getByRole('alertdialog')
    .getByRole('button', { name: 'Restore', exact: true })
    .click();
  await expect.poll(async () => (await getCase()).isArchived).toBe(false);
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings/${opening.slug}`);
  await hiring.getByRole('tab', { name: 'Definition', exact: true }).click();
  const description = 'Backend: .NET OR Java. Cloud experience is optional.';
  await hiring.getByLabel('Description', { exact: true }).fill(description);
  const descriptionControls = hiring.getByRole('group', {
    name: 'Description display and formatting',
    exact: true,
  });
  await descriptionControls.getByRole('button', { name: 'Format with AI', exact: true }).click();
  const openingFormatting = hiring.getByRole('dialog', { name: 'Format Description', exact: true });
  await openingFormatting.getByRole('button', { name: 'Format text', exact: true }).click();
  await expect(
    openingFormatting.getByRole('button', { name: 'Apply formatting', exact: true }),
  ).toBeEnabled();
  await hiring.screenshot({
    path: '.artifacts/hiring/candidates/mobile-text-formatting.png',
    fullPage: true,
  });
  await openingFormatting.getByRole('button', { name: 'Apply formatting', exact: true }).click();
  await descriptionControls.getByRole('button', { name: 'Preview', exact: true }).click();
  const descriptionPreview = hiring.getByRole('region', {
    name: 'Description preview',
    exact: true,
  });
  await expect(
    descriptionPreview.getByRole('heading', { name: 'Source text', exact: true }),
  ).toBeVisible();
  await descriptionControls.getByRole('button', { name: 'Edit source', exact: true }).click();
  await hiring
    .getByLabel('Description', { exact: true })
    .fill(
      '# Safe preview\n\n[Unsafe link](javascript:alert(1))\n\n![Remote image](https://example.test/tracker.png)\n\n<script>window.unsafeMarkdown = true</script>',
    );
  await descriptionControls.getByRole('button', { name: 'Preview', exact: true }).click();
  await expect(
    descriptionPreview.getByRole('heading', { name: 'Safe preview', exact: true }),
  ).toBeVisible();
  await expect(descriptionPreview.locator('script, img, [href^="javascript:"]')).toHaveCount(0);
  await expectSaved(hiring.getByRole('tabpanel', { name: 'Definition', exact: true }));
  await hiring.getByRole('tab', { name: 'Candidates', exact: true }).click();
  await expect(hiring.getByRole('link', { name: 'Morgan Rivera', exact: true })).toBeVisible();
  await hiring.getByRole('button', { name: 'Add candidate', exact: true }).click();
  const add = hiring.getByRole('dialog', { name: 'Add candidate', exact: true });
  await add.getByRole('tab', { name: 'New candidate', exact: true }).click();
  await add.getByLabel('Candidate name', { exact: true }).fill('Taylor Quinn');
  await add.getByLabel('Contact email', { exact: true }).fill('morgan@example.test');
  await expect(
    add.getByRole('region', { name: 'Possible existing candidates', exact: true }),
  ).toContainText('Morgan Rivera');
  await add.getByLabel('Contact email', { exact: true }).fill('taylor@example.test');
  await add.getByLabel('Recruiting system (optional)', { exact: true }).fill('Test ATS');
  await add.getByLabel('External recruiting reference', { exact: true }).fill('taylor-42');
  await add.getByLabel('CV text', { exact: true }).fill('Taylor reports Python API work.');
  await add
    .getByLabel('Candidate background notes', { exact: true })
    .fill('Shared recruiter background for Taylor.');
  await add
    .getByRole('checkbox', {
      name: 'Use candidate background notes in this Opening’s brief',
      exact: true,
    })
    .check();
  await hiring.screenshot({
    path: '.artifacts/hiring/candidates/mobile-add-candidate.png',
    fullPage: true,
  });
  await add.getByRole('button', { name: 'Create and add', exact: true }).click();
  await expect(hiring.getByRole('heading', { name: 'Taylor Quinn', exact: true })).toBeVisible();
  await expect(hiring.getByLabel('Screening notes', { exact: true })).toHaveValue('');
  await expect(
    hiring.getByRole('region', { name: 'Candidate background notes', exact: true }),
  ).toContainText('Shared recruiter background for Taylor.');
  const taylorCaseSlug = new URL(hiring.url()).pathname.split('/').at(-1)!;
  const taylorCase = (await (
    await hiring.request.get(`${root}/considerations/${taylorCaseSlug}`)
  ).json()) as Consideration;
  await hiring.getByRole('link', { name: 'Edit candidate CV', exact: true }).click();
  await expectScreen(
    hiring,
    /\/candidates\/candidate-.*tab=sources/,
    hiring.getByRole('textbox', { name: 'CV text', exact: true }),
  );
  await expect(hiring.getByRole('textbox', { name: 'CV text', exact: true })).toHaveValue(
    'Taylor reports Python API work.',
  );
  await hiring
    .getByLabel('CV text', { exact: true })
    .fill('Taylor reports Python API work and queue delivery.');
  const getTaylor = async () =>
    (await (
      await hiring.request.get(`${root}/candidates/${taylorCase.candidate.slug}`)
    ).json()) as Candidate;
  await expect.poll(async () => (await getTaylor()).sources.cvText).toContain('queue delivery');
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/considerations/${taylorCaseSlug}`);
  await expect(hiring.getByRole('region', { name: 'CV text', exact: true })).not.toContainText(
    'queue delivery',
  );
  await hiring.getByRole('button', { name: 'Use current candidate CV', exact: true }).click();
  await expect(hiring.getByRole('region', { name: 'CV text', exact: true })).toContainText(
    'queue delivery',
  );
  await expect(hiring.getByLabel('Screening notes', { exact: true })).toHaveValue('');
  await expect(
    hiring.getByRole('region', { name: 'Candidate background notes', exact: true }),
  ).toContainText('Shared recruiter background for Taylor.');

  const another = (await (
    await hiring.request.post(`${root}/openings`, { headers })
  ).json()) as Opening;
  await hiring.goto(`${hiringOrigin}/organizations/${slug}/openings/${another.slug}`);
  await hiring.getByRole('tab', { name: 'Candidates', exact: true }).click();
  await hiring.getByRole('button', { name: 'Add candidate', exact: true }).click();
  await add.getByRole('combobox', { name: 'Find a candidate', exact: true }).fill('Morgan');
  await hiring.getByRole('option', { name: /Morgan Rivera/ }).click();
  await add
    .getByRole('checkbox', {
      name: 'Use candidate background notes in this Opening’s brief',
      exact: true,
    })
    .check();
  await add.getByRole('button', { name: 'Add to Opening', exact: true }).click();
  await expect(hiring.getByRole('heading', { name: 'Morgan Rivera', exact: true })).toBeVisible();
  await expect(hiring.getByRole('region', { name: 'CV text', exact: true })).toContainText(
    'Recruiter added a newer source note.',
  );
  await expect(hiring.getByLabel('Screening notes', { exact: true })).toHaveValue('');
  await expect(
    hiring.getByRole('region', { name: 'Candidate background notes', exact: true }),
  ).toContainText('Reusable recruiter background.');
  expect((await getCase()).context.screeningNotes).toBe('Ask for concrete recovery examples.');
});
