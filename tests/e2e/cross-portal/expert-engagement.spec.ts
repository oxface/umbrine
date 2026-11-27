import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, organizationOrigin, projectsOrigin } from '../environment';
import { expect, newAppContext, test, type APIResponse, type Page } from '../fixtures';
import { register } from '../identity';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { createOrganization } from '../organizations';
import { chooseOption, expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];
const skillName = 'Bare-metal Kubernetes';
const title = 'Kubernetes pre-sales discovery';
const description =
  'Join a customer discovery call and identify installation and support constraints.';

async function body<T>(response: APIResponse): Promise<T> {
  if (!response.ok()) {
    const problem = (await response.json().catch(() => null)) as { title?: string } | null;
    throw new Error(
      `${new URL(response.url()).pathname} returned ${response.status()} ${problem?.title ?? ''}`,
    );
  }
  return (await response.json()) as T;
}

async function seedConfirmedSkill({
  coordinator,
  api,
  coordinatorId,
  personSlug,
  headers,
}: {
  coordinator: Page;
  api: string;
  coordinatorId: string;
  personSlug: string;
  headers: Record<string, string>;
}) {
  let skill = await body<Schema['SkillDetail']>(
    await coordinator.request.post(`${api}/growth/skills`, { headers }),
  );
  const skillPath = `${api}/growth/skills/${skill.slug}`;
  skill = await body<Schema['SkillDetail']>(
    await coordinator.request.put(`${skillPath}/draft`, {
      headers,
      data: {
        expectedVersion: skill.version,
        content: {
          name: skillName,
          description: 'Install and operate Kubernetes clusters on physical infrastructure.',
          sourceText: '',
          levels: [
            {
              key: 'advanced',
              label: 'Advanced',
              description: '',
              includesLowerLevels: true,
              lowerLevelExceptions: '',
              points: [
                {
                  key: 'installation',
                  description: 'Operate a cluster on physical servers.',
                  requiredXp: null,
                },
              ],
            },
          ],
        },
      },
    }),
  );
  await expect(
    await coordinator.request.post(`${skillPath}/publish`, {
      headers,
      data: { expectedVersion: skill.version },
    }),
  ).toBeOK();

  let review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.post(`${api}/growth/performance-reviews`, {
      headers,
      data: { personSlug },
    }),
  );
  const reviewPath = `${api}/growth/performance-reviews/${review.id}`;
  review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.put(`${reviewPath}/preparation`, {
      headers,
      data: {
        expectedVersion: review.version,
        content: {
          ...review.preparation,
          consolidatorUserId: coordinatorId,
          approverUserId: coordinatorId,
          stages: [
            {
              key: 'assessor',
              name: 'Independent assessment',
              participants: [{ userId: coordinatorId, required: true }],
            },
          ],
          skills: [
            { skillSlug: skill.slug, revision: 1, targetLevelKey: 'advanced', pointKeys: [] },
          ],
        },
      },
    }),
  );
  review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.post(`${reviewPath}/initiate`, {
      headers,
      data: { expectedVersion: review.version },
    }),
  );

  review = await body<Schema['PerformanceReviewDetail']>(await coordinator.request.get(reviewPath));
  const participant = review.participants.find((item) => item.person.userId === coordinatorId)!;
  expect(participant.canEdit).toBe(true);
  const participantId = participant.id;
  const participantPath = `${reviewPath}/participants/${participantId}`;
  const finding: Schema['ReviewSkillFinding'] = {
    skillSlug: skill.slug,
    outcome: 'Demonstrated',
    levelKey: 'advanced',
    narrative: 'Operating clusters on a physical server fleet.',
    assessedPointKeys: ['installation'],
    deferralReason: '',
    levelDecision: 'Retain',
  };
  review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.put(`${participantPath}/draft`, {
      headers,
      data: {
        expectedVersion: participant.version,
        content: { skills: [finding], overallConclusion: 'Evidence recorded.' },
      },
    }),
  );
  await expect(
    await coordinator.request.post(`${participantPath}/submit`, {
      headers,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.participants.find(
          (participant) => participant.id === participantId,
        )!.version,
      },
    }),
  ).toBeOK();

  review = await body<Schema['PerformanceReviewDetail']>(await coordinator.request.get(reviewPath));
  review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.put(`${reviewPath}/consolidation`, {
      headers,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.consolidation!.version,
        content: {
          skills: [{ ...finding, levelDecision: 'Confirm' }],
          overallConclusion: 'Current expertise confirmed.',
        },
      },
    }),
  );
  review = await body<Schema['PerformanceReviewDetail']>(
    await coordinator.request.post(`${reviewPath}/consolidation/submit`, {
      headers,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.consolidation!.version,
      },
    }),
  );
  await expect(
    await coordinator.request.post(`${reviewPath}/decision`, {
      headers,
      data: {
        expectedVersion: review.version,
        consolidationVersion: review.consolidation!.version,
        approve: true,
        reason: '',
      },
    }),
  ).toBeOK();
}

test('a coordinator finds a confirmed expert, receives an Inbox acceptance and assigns reportable work later', async ({
  page: coordinator,
  browser,
}, testInfo) => {
  test.slow();
  const stamp = Date.now();
  const expertContext = await newAppContext(browser);
  const otherContext = await newAppContext(browser);
  try {
    await coordinator.goto('/');
    await register(coordinator, `expert-requester-${stamp}`, undefined, {
      first: 'Casey',
      last: 'Vale',
    });
    const organizationName = 'Aster Advisory';
    const organizationSlug = await createOrganization(coordinator, organizationName);
    const api = `${organizationOrigin}/api/organizations/${organizationSlug}`;
    const owner = await body<Schema['SessionResponse']>(
      await coordinator.request.get(`${organizationOrigin}/api/session`),
    );
    const headers = { 'X-CSRF-TOKEN': owner.csrfToken };
    async function grant(userId: string, permission: string) {
      await expect(
        await coordinator.request.put(`${api}/business-grants/${userId}`, {
          headers,
          data: { permission, isGranted: true, expectedVersion: 0 },
        }),
      ).toBeOK();
    }
    for (const permission of [
      'projects.expert-requests.manage',
      'projects.catalogue.manage',
      'projects.assignments.manage',
      'personnel.people.manage',
      'personnel.people.link-accounts',
      'personnel.people.assign-hr',
      'growth.framework.maintain',
      'growth.review.prepare',
      'growth.review.contribute',
      'growth.review.consolidate',
      'growth.review.approve',
    ])
      await grant(owner.user.id, permission);

    await coordinator.getByRole('tab', { name: 'Membership', exact: true }).click();
    const expertUsername = `project-expert-${stamp}`;
    const email = `${expertUsername}@example.test`;
    await coordinator.getByLabel('Recipient email').fill(email);
    await coordinator.getByRole('button', { name: 'Send invitation', exact: true }).click();
    const membership = coordinator.getByLabel('Invitation link', { exact: true });
    await expect(membership).toBeVisible();
    const expert = await expertContext.newPage();
    await expert.goto(await membership.inputValue());
    await register(expert, expertUsername, email, { first: 'Riley', last: 'Chen' });
    await expert.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(
      expert.getByRole('link', { name: 'Open organization', exact: true }),
    ).toBeVisible();
    const employee = await body<Schema['SessionResponse']>(
      await expert.request.get(`${organizationOrigin}/api/session`),
    );

    let person = await body<Schema['PersonDetail']>(
      await coordinator.request.post(`${api}/personnel/people`, {
        headers,
        data: { displayName: 'Riley Chen', contactEmail: null },
      }),
    );
    const personPath = `${api}/personnel/people/${person.slug}`;
    person = await body<Schema['PersonDetail']>(
      await coordinator.request.post(`${personPath}/apply`, {
        headers,
        data: { expectedVersion: person.version },
      }),
    );
    person = await body<Schema['PersonDetail']>(
      await coordinator.request.put(`${personPath}/account`, {
        headers,
        data: { userId: employee.user.id, expectedVersion: person.version },
      }),
    );
    await expect(
      await coordinator.request.put(`${personPath}/responsible-hr`, {
        headers,
        data: { userId: owner.user.id, isAssigned: true, expectedVersion: person.version },
      }),
    ).toBeOK();

    const otherUsername = `partial-expert-${stamp}`;
    const otherEmail = `${otherUsername}@example.test`;
    const otherInvite = await body<Schema['CreatedInvitation']>(
      await coordinator.request.post(`${api}/invitations`, {
        headers,
        data: { email: otherEmail },
      }),
    );
    const other = await otherContext.newPage();
    await other.goto(`${organizationOrigin}/invitations/${otherInvite.token}`);
    await register(other, otherUsername, otherEmail, { first: 'Alex', last: 'Morgan' });
    await other.getByRole('button', { name: 'Accept invitation', exact: true }).click();
    await expect(other.getByRole('link', { name: 'Open organization', exact: true })).toBeVisible();
    const otherSession = await body<Schema['SessionResponse']>(
      await other.request.get(`${organizationOrigin}/api/session`),
    );
    const otherDraft = await body<Schema['PersonDetail']>(
      await coordinator.request.post(`${api}/personnel/people`, {
        headers,
        data: { displayName: 'Alex Morgan', contactEmail: null },
      }),
    );
    const otherPath = `${api}/personnel/people/${otherDraft.slug}`;
    const otherPerson = await body<Schema['PersonDetail']>(
      await coordinator.request.post(`${otherPath}/apply`, {
        headers,
        data: { expectedVersion: otherDraft.version },
      }),
    );
    await expect(
      await coordinator.request.put(`${otherPath}/account`, {
        headers,
        data: { userId: otherSession.user.id, expectedVersion: otherPerson.version },
      }),
    ).toBeOK();
    const technologyPath = '/employee/technology-experience';
    const lastUsedOn = new Date(stamp - 86_400_000).toISOString().slice(0, 10);
    const otherHeaders = { 'X-CSRF-TOKEN': otherSession.csrfToken };
    const managed = await body<Schema['TechnologyExperience']>(
      await other.request.post(`${api}${technologyPath}`, {
        headers: otherHeaders,
        data: {
          technologies: ['Kubernetes'],
          deploymentContext: 'Managed',
          provider: 'AWS',
          activity: 'Maintained an EKS deployment.',
          lastUsedOn,
          expectedVersion: null,
        },
      }),
    );
    await expect(
      await other.request.post(`${api}${technologyPath}`, {
        headers: otherHeaders,
        data: {
          technologies: ['Nginx'],
          deploymentContext: 'Bare metal',
          provider: 'Hetzner',
          activity: 'Hosted a website.',
          lastUsedOn,
          expectedVersion: null,
        },
      }),
    ).toBeOK();

    const profile = `${employeeOrigin}/organizations/${organizationSlug}/technology-experience`;
    await expert.goto(profile);
    const add = expert.getByRole('button', { name: 'Add experience', exact: true });
    await expectScreen(expert, profile, add);
    await add.click();
    const editor = expert.getByRole('form', { name: 'Technology experience entry', exact: true });
    await editor
      .getByLabel('Technologies (comma-separated)', { exact: true })
      .fill('k8s, Kubernetes');
    await editor.getByLabel('Deployment context (optional)', { exact: true }).fill('Bare-metal');
    await editor.getByLabel('Provider (optional)', { exact: true }).fill('OVHcloud');
    await editor
      .getByLabel('What did you do?', { exact: true })
      .fill('Provisioned Kubernetes clusters.');
    await editor.getByLabel('Last used', { exact: true }).fill(lastUsedOn);
    await editor.getByRole('button', { name: 'Save experience', exact: true }).click();
    await expect(editor).toBeHidden();
    await expect(expert.getByRole('heading', { name: 'Kubernetes', exact: true })).toBeVisible();
    await expert.getByRole('button', { name: 'Edit experience', exact: true }).click();
    const activity = 'Operated and upgraded Kubernetes clusters on bare-metal servers.';
    await editor.getByLabel('What did you do?', { exact: true }).fill(activity);
    await editor.getByRole('button', { name: 'Save experience', exact: true }).click();
    await expect(editor).toBeHidden();
    await expect(expert.getByText(activity, { exact: true })).toBeVisible();
    await expert.screenshot({
      path: testInfo.outputPath('employee-technology-profile.png'),
      fullPage: true,
      animations: 'disabled',
    });
    const expertHeaders = { 'X-CSRF-TOKEN': employee.csrfToken };
    await expect(
      await expert.request.delete(
        `${api}${technologyPath}/${managed.id}?expectedVersion=${managed.version}`,
        { headers: expertHeaders },
      ),
    ).not.toBeOK();
    await expect(
      await other.request.get(`${api}/projects/expert-requests/matches?technologies=k8s`),
    ).not.toBeOK();

    await seedConfirmedSkill({
      coordinator,
      api,
      coordinatorId: owner.user.id,
      personSlug: person.slug,
      headers,
    });
    const projectsArea = `${projectsOrigin}/organizations/${organizationSlug}`;
    await coordinator.goto(`${projectsArea}/projects`);
    await expectScreen(
      coordinator,
      `${projectsArea}/projects`,
      coordinator.getByRole('heading', { level: 1, name: 'Projects', exact: true }),
    );
    const navigation = coordinator.getByRole('dialog', { name: 'Projects', exact: true });
    await openPopup(
      coordinator.getByRole('button', {
        name: 'Open navigation',
        exact: true,
        includeHidden: true,
      }),
      navigation,
    );
    await navigation.getByRole('link', { name: 'Expert requests', exact: true }).click();
    const requestsPath = `${projectsArea}/expert-requests`;
    await expectScreen(
      coordinator,
      requestsPath,
      coordinator.getByRole('heading', { name: 'Expert requests', exact: true }),
    );
    await coordinator.getByRole('link', { name: 'New expert request', exact: true }).click();
    await expectScreen(
      coordinator,
      `${requestsPath}/new`,
      coordinator.getByRole('heading', { name: 'New expert request', exact: true }),
    );
    const request = coordinator.getByRole('form', { name: 'Request details', exact: true });
    const send = request.getByRole('button', { name: 'Send invitations', exact: true });
    await expect(send).toBeDisabled();
    const lookup = coordinator.getByRole('button', {
      name: 'Search by name or reviewed skill',
      exact: true,
    });
    await lookup.click();
    await coordinator.getByLabel('Skill or person name', { exact: true }).fill(skillName);
    await coordinator.getByRole('button', { name: 'Find matches', exact: true }).click();
    const matches = coordinator.getByRole('table', { name: 'Matching experts', exact: true });
    const candidate = matches.getByRole('row', { name: /Riley Chen/ });
    await expect(candidate.getByText(skillName, { exact: true })).toBeVisible();
    await expect(candidate.getByText(/Approved review.*Advanced/)).toBeVisible();
    await lookup.click();
    const technologyTerms = coordinator.getByLabel('Technologies (comma-separated)', {
      exact: true,
    });
    const deployment = coordinator.getByLabel('Required deployment context (optional)', {
      exact: true,
    });
    const provider = coordinator.getByLabel('Preferred provider (optional)', { exact: true });
    const matchProfiles = coordinator.getByRole('button', { name: 'Match profiles', exact: true });
    const suggestions = coordinator.getByRole('group', {
      name: 'Technology spelling suggestions',
      exact: true,
    });
    await technologyTerms.fill('Kubernets');
    await deployment.fill('bare metal');
    await provider.fill('Hetzner');
    await matchProfiles.click();
    const correction = suggestions.getByRole('button', {
      name: 'Use Kubernetes for Kubernets',
      exact: true,
    });
    await expect(correction).toBeVisible();
    await expect(
      coordinator.getByText('No experts match this search.', { exact: true }),
    ).toBeVisible();
    await coordinator.screenshot({
      path: testInfo.outputPath('expert-technology-suggestion.png'),
      fullPage: true,
      animations: 'disabled',
    });
    await correction.click();
    await expect(technologyTerms).toHaveValue('Kubernetes');
    await expect(deployment).toHaveValue('bare metal');
    await expect(provider).toHaveValue('Hetzner');
    await expect(candidate.getByText('Meets requirements', { exact: true })).toBeVisible();

    const suggestionApi = `${api}/projects/expert-requests/technology-suggestions`;
    const spelling = await body<Schema['ExpertTechnologySuggestion'][]>(
      await coordinator.request.get(suggestionApi, {
        params: { technologies: 'Kuberentes,Confluence' },
      }),
    );
    expect(spelling).toEqual([{ enteredTerm: 'Kuberentes', suggestedTerm: 'Kubernetes' }]);
    expect(
      (await other.request.get(suggestionApi, { params: { technologies: 'Kubernets' } })).status(),
    ).toBe(403);

    await technologyTerms.fill('k8s, Kubernetes');
    await matchProfiles.click();
    const rankedRows = matches.locator('tbody').getByRole('row');
    await expect(rankedRows).toHaveCount(2);
    await expect(suggestions).toHaveCount(0);
    await expect(rankedRows.nth(0)).toContainText('Riley Chen');
    await expect(rankedRows.nth(1)).toContainText('Alex Morgan');
    await expect(candidate.getByText(activity, { exact: true })).toBeVisible();
    await expect(candidate.getByText('Meets requirements', { exact: true })).toBeVisible();
    await expect(candidate.getByText('Self-reported', { exact: true })).toBeVisible();
    await expect(candidate.getByText(/Approved review.*Advanced/)).toBeVisible();
    await expect(rankedRows.nth(1).getByText('Partial match', { exact: true })).toBeVisible();
    await expect(rankedRows.nth(1).getByText('Hosted a website.', { exact: true })).toHaveCount(0);
    await coordinator.screenshot({
      path: testInfo.outputPath('ranked-expert-candidates.png'),
      fullPage: true,
      animations: 'disabled',
    });
    const selectExpert = candidate.getByRole('checkbox', {
      name: 'Select Riley Chen',
      exact: true,
    });
    await selectExpert.check();
    const recipient = request.getByRole('button', { name: 'Remove Riley Chen', exact: true });
    await recipient.click();
    await expect(selectExpert).not.toBeChecked();
    await expect(send).toBeDisabled();
    await selectExpert.check();
    await expect(recipient).toBeVisible();
    await request.getByLabel('Request title', { exact: true }).fill(title);
    await request.getByLabel('What help is needed?', { exact: true }).fill(description);
    const startsOn = new Date(stamp + 7 * 86_400_000).toISOString().slice(0, 10);
    const endsOn = new Date(stamp + 20 * 86_400_000).toISOString().slice(0, 10);
    const overlapEnd = new Date(stamp + 9 * 86_400_000).toISOString().slice(0, 10);
    const bookedProject = await body<Schema['Project']>(
      await coordinator.request.post(`${api}/projects`, {
        headers,
        data: { name: 'Atlas rollout', customerAccountId: null },
      }),
    );
    await expect(
      await coordinator.request.post(`${api}/projects/${bookedProject.id}/assignments`, {
        headers,
        data: {
          personId: person.id,
          responsibility: 'Release support',
          startsOn: lastUsedOn,
          endsOn: overlapEnd,
        },
      }),
    ).toBeOK();
    await expect(
      await expert.request.post(`${personPath}/absences/sickness`, {
        headers: expertHeaders,
        data: { period: { startOn: startsOn, endOn: startsOn, hours: 2 }, isPaid: true },
      }),
    ).toBeOK();

    const scheduleApi = `${api}/projects/expert-requests/schedule-context`;
    const params = { personIds: person.id, startsOn, endsOn };
    const overlap = {
      projectName: 'Atlas rollout',
      responsibility: 'Release support',
      startsOn,
      endsOn: overlapEnd,
    };
    expect(
      await body<Schema['ExpertScheduleContext'][]>(
        await coordinator.request.get(scheduleApi, { params }),
      ),
    ).toEqual([{ personId: person.id, assignments: [overlap], unavailability: null }]);
    expect((await other.request.get(scheduleApi, { params })).status()).toBe(403);
    await grant(otherSession.user.id, 'projects.expert-requests.manage');
    expect(
      await body<Schema['ExpertScheduleContext'][]>(
        await other.request.get(scheduleApi, { params }),
      ),
    ).toEqual([{ personId: person.id, assignments: null, unavailability: null }]);
    await grant(owner.user.id, 'personnel.absence.coordinate');
    expect(
      await body<Schema['ExpertScheduleContext'][]>(
        await coordinator.request.get(scheduleApi, { params }),
      ),
    ).toEqual([
      {
        personId: person.id,
        assignments: [overlap],
        unavailability: [{ startsOn, endsOn: startsOn, hours: 2 }],
      },
    ]);

    await request.getByLabel('Start date', { exact: true }).fill(startsOn);
    await request.getByLabel('End date', { exact: true }).fill(endsOn);
    const draftSchedule = request.getByRole('region', { name: 'Schedule context', exact: true });
    await expect(draftSchedule.getByText(/Atlas rollout.*Release support/)).toBeVisible();
    await expect(draftSchedule.getByText(/2 hours/)).toBeVisible();
    await draftSchedule.screenshot({
      path: testInfo.outputPath('expert-invitation-schedule.png'),
      animations: 'disabled',
    });
    await request.getByLabel('Expected hours (optional)', { exact: true }).fill('2.5');
    const cadence = request.getByRole('combobox', { name: 'Effort period', exact: true });
    await cadence.click();
    await chooseOption(cadence, coordinator.getByRole('option', { name: 'Per week', exact: true }));
    await coordinator.screenshot({
      path: testInfo.outputPath('expert-discovery.png'),
      fullPage: true,
      animations: 'disabled',
    });
    const desktopSize = coordinator.viewportSize()!;
    await coordinator.setViewportSize({ width: 390, height: 844 });
    await expectNoHorizontalOverflow(coordinator);
    await coordinator.screenshot({
      path: testInfo.outputPath('expert-discovery-mobile.png'),
      fullPage: true,
      animations: 'disabled',
    });
    await coordinator.setViewportSize(desktopSize);
    await send.click();
    await expectScreen(
      coordinator,
      new RegExp(`^${requestsPath}/[a-f0-9-]{36}$`),
      coordinator.getByRole('heading', { name: title, exact: true }),
    );
    await expect(
      coordinator.getByText('Kubernetes · bare metal · Hetzner preferred', { exact: true }),
    ).toBeVisible();
    await expect(
      coordinator.getByText('2.5 hours per week per invitee', { exact: true }),
    ).toBeVisible();
    const detail = coordinator.url();
    const invitations = coordinator.getByRole('table', { name: 'Invitations', exact: true });
    await expect(invitations.getByText('Awaiting response', { exact: true })).toBeVisible();
    await expect(invitations.getByRole('button', { name: /Assign Riley/ })).toHaveCount(0);

    const inboxUrl = `${employeeOrigin}/organizations/${organizationSlug}/inbox`;
    const notificationsUrl = `${employeeOrigin}/organizations/${organizationSlug}/notifications`;
    await expert.setViewportSize({ width: 390, height: 844 });
    await expert.goto(notificationsUrl);
    const openInvitation = expert.getByRole('link', { name: 'Open expert invitation' });
    await expectScreen(expert, notificationsUrl, openInvitation);
    const invitationHref = await openInvitation.getAttribute('href');
    expect(invitationHref).toMatch(/\/inbox\?expert=[a-f0-9-]{36}$/);
    const mail = await readMail(expert, email, /^Expert invitation received$/, invitationHref!);
    expect(mail.Text).not.toContain(title);
    await expectNoHorizontalOverflow(expert);
    await expert.screenshot({
      path: testInfo.outputPath('expert-invitation-notification.png'),
      fullPage: true,
      animations: 'disabled',
    });
    await openInvitation.click();
    await expectScreen(
      expert,
      new URL(invitationHref!, employeeOrigin).href,
      expert.getByRole('button', { name: 'Accept request', exact: true }),
    );
    await expect(expert.getByText(description, { exact: true })).toBeVisible();
    await expert.goto(inboxUrl);
    const task = expert.getByRole('button', {
      name: /Respond to expert request.*Kubernetes pre-sales discovery/,
    });
    await expectScreen(expert, inboxUrl, task);
    await task.click();
    const workspace = expert.getByRole('region', { name: 'Task workspace', exact: true });
    await expect(workspace.getByText(description, { exact: true })).toBeVisible();
    await expect(
      workspace.getByText('Kubernetes · bare metal · Hetzner preferred', { exact: true }),
    ).toBeVisible();
    await expect(
      workspace.getByText('2.5 hours per week per invitee', { exact: true }),
    ).toBeVisible();
    await expectNoHorizontalOverflow(expert);
    await expert.screenshot({
      path: testInfo.outputPath('expert-invitation-inbox-mobile.png'),
      fullPage: true,
      animations: 'disabled',
    });
    await workspace.getByRole('button', { name: 'Accept request', exact: true }).click();
    await expect(task).toHaveCount(0);
    await expert.goto(notificationsUrl);
    await expect(openInvitation).toHaveCount(0);
    await coordinator.goto(notificationsUrl);
    const responseLink = coordinator.getByRole('link', { name: 'Open expert request' });
    await expectScreen(coordinator, notificationsUrl, responseLink);
    await expect(responseLink).toHaveAttribute('href', detail);
    const responseMail = await readMail(
      coordinator,
      `expert-requester-${stamp}@example.test`,
      /^Expert invitation accepted$/,
      detail,
    );
    expect(responseMail.Text).not.toContain(title);
    await coordinator.screenshot({
      path: testInfo.outputPath('expert-response-notification.png'),
      fullPage: true,
      animations: 'disabled',
    });

    const project = await body<Schema['Project']>(
      await coordinator.request.post(`${api}/projects`, {
        headers,
        data: { name: 'Customer advisory', customerAccountId: null },
      }),
    );
    const article = await body<Schema['ProjectArticle']>(
      await coordinator.request.post(`${api}/projects/${project.id}/articles`, {
        headers,
        data: { name: 'Discovery' },
      }),
    );
    await responseLink.click();
    const assign = invitations.getByRole('button', {
      name: 'Assign Riley Chen to a project',
      exact: true,
    });
    await expectScreen(coordinator, detail, assign);
    await assign.click();
    const panel = coordinator.getByRole('dialog', {
      name: 'Assign Riley Chen to a project',
      exact: true,
    });
    const picker = panel.getByRole('combobox', { name: 'Project name', exact: true });
    await picker.click();
    await chooseOption(
      picker,
      coordinator.getByRole('option', { name: project.name, exact: true }),
    );
    await panel.getByRole('button', { name: 'Create assignment', exact: true }).click();
    await expect(panel).toBeHidden();
    await expect(
      invitations.getByText('Project assignment created', { exact: true }),
    ).toBeVisible();
    await coordinator.screenshot({
      path: testInfo.outputPath('expert-coordinator-assignment.png'),
      fullPage: true,
      animations: 'disabled',
    });
    const assignments = await body<Schema['ProjectAssignment'][]>(
      await coordinator.request.get(`${api}/projects/${project.id}/assignments`),
    );
    expect(assignments).toMatchObject([
      { personId: person.id, startsOn, endsOn, responsibility: title },
    ]);
    const available = await body<Schema['Project'][]>(
      await expert.request.get(`${api}/projects/mine?workDate=${startsOn}`),
    );
    expect(available.find((item) => item.id === project.id)).toMatchObject({ articles: [article] });

    await expert.goto(profile);
    await expectScreen(expert, profile, expert.getByText(activity, { exact: true }));
    const removePrompt = expert.getByRole('alertdialog', {
      name: 'Remove this experience?',
      exact: true,
    });
    await openPopup(
      expert.getByRole('button', {
        name: 'Remove Kubernetes experience',
        exact: true,
        includeHidden: true,
      }),
      removePrompt,
    );
    await removePrompt.getByRole('button', { name: 'Remove', exact: true }).click();
    await expect(expert.getByText(activity, { exact: true })).toHaveCount(0);
    const afterRemoval = await body<Schema['ExpertCandidate'][]>(
      await coordinator.request.get(`${api}/projects/expert-requests/matches?technologies=k8s`),
    );
    expect(
      afterRemoval.find((candidate) => candidate.personId === person.id)?.experience,
    ).toBeNull();

    const opportunityTitle = 'Review the pre-sales migration plan';
    await coordinator.goto(`${requestsPath}/new`);
    const delivery = coordinator.getByRole('combobox', {
      name: 'How will people join?',
      exact: true,
    });
    await expectScreen(coordinator, `${requestsPath}/new`, delivery);
    await delivery.click();
    await chooseOption(
      delivery,
      coordinator.getByRole('option', { name: 'Publish to selected employees', exact: true }),
    );
    await coordinator
      .getByRole('button', { name: 'Search by name or reviewed skill', exact: true })
      .click();
    await coordinator.getByLabel('Skill or person name', { exact: true }).fill('Riley Chen');
    await coordinator.getByRole('button', { name: 'Find matches', exact: true }).click();
    await coordinator.getByRole('checkbox', { name: 'Select Riley Chen', exact: true }).check();
    await request.getByLabel('Request title', { exact: true }).fill(opportunityTitle);
    await request
      .getByLabel('What help is needed?', { exact: true })
      .fill('Review the migration steps with the project team.');
    await request.getByLabel('Start date', { exact: true }).fill(startsOn);
    await request.getByLabel('End date', { exact: true }).fill(endsOn);
    await request.getByLabel('Expected hours (optional)', { exact: true }).fill('3');
    await request.getByLabel('Interest deadline', { exact: true }).fill(startsOn);
    await request.getByRole('button', { name: 'Publish opportunity', exact: true }).click();
    await expectScreen(
      coordinator,
      new RegExp(`^${requestsPath}/[a-f0-9-]{36}$`),
      coordinator.getByRole('heading', { name: opportunityTitle, exact: true }),
    );
    const publishedUrl = coordinator.url();
    const opportunityId = new URL(publishedUrl).pathname.split('/').at(-1)!;
    const employeeApi = `${api}/employee/opportunities`;
    const coordinatorApi = `${api}/projects/expert-requests`;
    expect(
      await body<Schema['EmployeeExpertOpportunity'][]>(await other.request.get(employeeApi)),
    ).toEqual([]);
    expect(
      (
        await other.request.post(`${employeeApi}/${opportunityId}/interest`, {
          headers: otherHeaders,
          data: { note: null },
        })
      ).status(),
    ).toBe(404);

    const opportunitiesUrl = `${employeeOrigin}/organizations/${organizationSlug}/opportunities`;
    await expert.goto(opportunitiesUrl);
    const opportunity = expert.getByRole('article', { name: opportunityTitle, exact: true });
    await expectScreen(expert, opportunitiesUrl, opportunity);
    await expect(opportunity.getByText('3 hours total per invitee', { exact: true })).toBeVisible();
    await expectNoHorizontalOverflow(expert);
    await expert.screenshot({
      path: testInfo.outputPath('employee-opportunity-mobile.png'),
      fullPage: true,
      animations: 'disabled',
    });
    const note = 'I am available for a review on the first day.';
    await opportunity
      .getByLabel('Experience or availability (optional)', { exact: true })
      .fill(note);
    await opportunity.getByRole('button', { name: 'Express interest', exact: true }).click();
    await expect(
      opportunity.getByRole('button', { name: 'Withdraw interest', exact: true }),
    ).toBeVisible();
    expect(
      (
        await expert.request.post(`${employeeApi}/${opportunityId}/interest`, {
          headers: expertHeaders,
          data: { note },
        })
      ).status(),
    ).toBe(409);
    await coordinator.reload();
    const responses = coordinator.getByRole('table', {
      name: 'Expressions of interest',
      exact: true,
    });
    const response = responses.getByRole('row', { name: /Riley Chen/ });
    await expectScreen(coordinator, publishedUrl, responses);
    await expect(response.getByText(note, { exact: true })).toBeVisible();
    const responseSchedule = coordinator.getByRole('region', {
      name: 'Schedule context',
      exact: true,
    });
    await expect(responseSchedule.getByText(/Atlas rollout.*Release support/)).toBeVisible();
    await expect(responseSchedule.getByText(/2 hours/)).toBeVisible();
    await coordinator.screenshot({
      path: testInfo.outputPath('coordinator-opportunity-responses.png'),
      fullPage: true,
      animations: 'disabled',
    });
    await response.getByRole('button', { name: 'Confirm participant', exact: true }).click();
    await expect(response.getByText('Selected', { exact: true })).toBeVisible();
    await coordinator.getByRole('button', { name: 'Close opportunity', exact: true }).click();
    await expect(coordinator.getByText('Opportunity closed', { exact: true })).toBeVisible();
    const participant = coordinator.getByRole('table', {
      name: 'Confirmed participants',
      exact: true,
    });
    await expect(
      participant.getByRole('button', { name: 'Assign Riley Chen to a project', exact: true }),
    ).toBeVisible();
    const confirmed = await body<Schema['ExpertRequestDetail']>(
      await coordinator.request.get(`${coordinatorApi}/${opportunityId}`),
    );
    const reviewProject = await body<Schema['Project']>(
      await coordinator.request.post(`${api}/projects`, {
        headers,
        data: { name: 'Migration review', customerAccountId: null },
      }),
    );
    const confirmedId = confirmed.invitations[0]!.id;
    const reviewAssignment = await body<Schema['ProjectAssignment']>(
      await coordinator.request.post(
        `${coordinatorApi}/${opportunityId}/invitations/${confirmedId}/assignment`,
        {
          headers,
          data: { projectId: reviewProject.id },
        },
      ),
    );
    expect(reviewAssignment).toMatchObject({
      personId: person.id,
      startsOn,
      endsOn,
      responsibility: opportunityTitle,
    });

    await expert.reload();
    await expectScreen(
      expert,
      opportunitiesUrl,
      opportunity.getByText('Selected', { exact: true }),
    );
    await expect(
      opportunity.getByRole('button', { name: 'Withdraw interest', exact: true }),
    ).toHaveCount(0);

    const organizationWide = await body<Schema['ExpertRequestDetail']>(
      await coordinator.request.post(`${coordinatorApi}/opportunities`, {
        headers,
        data: {
          title: 'Open documentation review',
          description: 'Review the team notes.',
          startsOn,
          endsOn,
          interestDeadline: startsOn,
          audience: 'Organization',
          personIds: [],
        },
      }),
    );
    await other.goto(opportunitiesUrl);
    const publicOpportunity = other.getByRole('article', {
      name: 'Open documentation review',
      exact: true,
    });
    await expectScreen(other, opportunitiesUrl, publicOpportunity);
    await publicOpportunity.getByRole('button', { name: 'Express interest', exact: true }).click();
    await publicOpportunity.getByRole('button', { name: 'Withdraw interest', exact: true }).click();
    await expect(publicOpportunity.getByText('Withdrawn', { exact: true })).toBeVisible();
    const afterWithdrawal = await body<Schema['ExpertRequestDetail']>(
      await coordinator.request.get(`${coordinatorApi}/${organizationWide.id}`),
    );
    const withdrawn = afterWithdrawal.opportunity!.responses[0]!;
    expect(
      (
        await coordinator.request.post(
          `${coordinatorApi}/opportunities/${organizationWide.id}/interest/${withdrawn.id}/select`,
          { headers },
        )
      ).status(),
    ).toBe(409);
  } finally {
    await otherContext.close();
    await expertContext.close();
  }
});
