import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  employeeOrigin,
  growthOrigin,
  hiringOrigin,
  mailOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import {
  expect,
  newAppContext,
  test,
  type APIResponse,
  type BrowserContext,
  type Page,
} from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { readMail } from '../mail';
import { expectScreen } from '../readiness';

const execute = promisify(execFile);
type Schema = components['schemas'];
type Review = Schema['PerformanceReviewDetail'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function headers(context: BrowserContext) {
  const session = await body<{ csrfToken: string }>(
    await context.request.get(growthOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

async function submit(context: BrowserContext, path: string, userId: string, skillSlug: string) {
  const auth = await headers(context);
  const review = await body<Review>(await context.request.get(path));
  const participant = review.participants.find((item) => item.person.userId === userId)!;
  const contribution = `${path}/participants/${participant.id}`;
  const saved = await body<Review>(
    await context.request.put(contribution + '/draft', {
      headers: auth,
      data: {
        expectedVersion: participant.version,
        content: {
          overallConclusion: 'Recorded the recovery exercise.',
          skills: [
            {
              skillSlug,
              outcome: 'Demonstrated',
              levelKey: 'basic',
              narrative: 'Explained recovery and verified that service was restored.',
              assessedPointKeys: ['practice'],
              deferralReason: '',
              levelDecision: 'Retain',
            },
          ],
        },
      },
    }),
  );
  await body<Review>(
    await context.request.post(contribution + '/submit', {
      headers: auth,
      data: {
        expectedReviewVersion: saved.version,
        expectedVersion: saved.participants.find((item) => item.id === participant.id)!.version,
      },
    }),
  );
}

test('Review notices follow assessment, consolidation, approval and result release @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const directory = browserFixtureDirectory('review-assignment-notices');
  const contexts: BrowserContext[] = [];
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Review contributions ${Date.now().toString(36)}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<'owner' | 'maintainer' | 'reader', { path: string; userId: string }>;
    };
    const { owner, maintainer, reader } = ready.sessions;
    for (const role of [owner, maintainer, reader])
      contexts.push(
        await newAppContext(browser, {
          storageState: role.path,
          viewport:
            role === maintainer ? { width: 390, height: 844 } : { width: 1440, height: 1000 },
        }),
      );

    const [hr, employee, assessor] = contexts;
    const auth = await headers(hr);
    const root = '/organizations/' + ready.organizationSlug;
    const api = growthOrigin + '/api' + root;
    const noticesUrl = employeeOrigin + root + '/notifications';
    const people = await body<Schema['PersonSummary'][]>(
      await hr.request.get(api + '/personnel/people'),
    );
    const person = people.find((item) => item.displayName === 'Review Alex Mentor')!;
    await body(
      await hr.request.put(`${api}/business-grants/${reader.userId}`, {
        headers: auth,
        data: { permission: 'growth.review.contribute', isGranted: true, expectedVersion: 0 },
      }),
    );

    await body(
      await hr.request.put(`${api}/business-grants/${reader.userId}`, {
        headers: auth,
        data: { permission: 'growth.review.approve', isGranted: true, expectedVersion: 0 },
      }),
    );

    const skill = await body<Schema['SkillDetail']>(
      await hr.request.post(api + '/growth/skills', { headers: auth }),
    );
    const skillPath = `${api}/growth/skills/${skill.slug}`;
    const draft = await body<Schema['SkillDetail']>(
      await hr.request.put(skillPath + '/draft', {
        headers: auth,
        data: {
          expectedVersion: skill.version,
          content: {
            name: 'Service recovery',
            description: '',
            sourceText: '',
            levels: [
              {
                key: 'basic',
                label: 'Basic',
                description: '',
                includesLowerLevels: true,
                lowerLevelExceptions: '',
                points: [
                  {
                    key: 'practice',
                    description: 'Demonstrate service recovery.',
                    requiredXp: null,
                  },
                ],
              },
            ],
          },
        },
      }),
    );
    await body(
      await hr.request.post(skillPath + '/publish', {
        headers: auth,
        data: { expectedVersion: draft.version },
      }),
    );

    const collection = api + '/growth/performance-reviews';
    const review = await body<Review>(
      await hr.request.post(collection, {
        headers: auth,
        data: { personSlug: person.slug },
      }),
    );
    const path = collection + '/' + review.id;
    const prepared = await body<Review>(
      await hr.request.put(path + '/preparation', {
        headers: auth,
        data: {
          expectedVersion: review.version,
          content: {
            ...review.preparation,
            title: 'Service recovery review',
            consolidatorUserId: owner.userId,
            approverUserId: reader.userId,
            stages: [
              {
                key: 'self',
                name: 'Self-assessment',
                participants: [{ userId: maintainer.userId, required: true }],
              },
              {
                key: 'assessment',
                name: 'Independent assessment',
                participants: [{ userId: reader.userId, required: true }],
              },
            ],
            skills: [
              { skillSlug: skill.slug, revision: 1, targetLevelKey: 'basic', pointKeys: [] },
            ],
          },
        },
      }),
    );
    const started = await body<Review>(
      await hr.request.post(path + '/initiate', {
        headers: auth,
        data: { expectedVersion: prepared.version },
      }),
    );
    const reviewUrl = growthOrigin + root + '/performance-reviews/' + review.id;
    const selfId = started.participants.find(
      (item) => item.person.userId === maintainer.userId,
    )!.id;
    const assessorId = started.participants.find(
      (item) => item.person.userId === reader.userId,
    )!.id;
    const selfUrl = reviewUrl + '?participantId=' + selfId;
    const assessorUrl = reviewUrl + '?participantId=' + assessorId;
    const noNotices = (page: Page) =>
      page.getByText('You have no active notifications.', { exact: true });
    const employeePage = await employee.newPage();
    const assessorPage = await assessor.newPage();

    await assessorPage.goto(noticesUrl);
    await expectScreen(assessorPage, noticesUrl, noNotices(assessorPage));
    await employeePage.goto(noticesUrl);
    const assigned = 'Performance review assessment assigned';
    const selfNotice = employeePage.getByRole('listitem').filter({ hasText: 'Self-assessment' });
    await expectScreen(employeePage, noticesUrl, selfNotice.getByText(assigned, { exact: true }));
    const selfLink = selfNotice.getByRole('link', { name: 'Resume assessment', exact: true });
    await expect(selfLink).toHaveAttribute('href', selfUrl);
    await expectNoHorizontalOverflow(employeePage);
    await employeePage.screenshot({
      path: info.outputPath('self-assessment-notification.png'),
      animations: 'disabled',
    });
    const selfMail = await readMail(
      employeePage,
      'review-maintainer@example.test',
      /^Performance review assessment assigned$/,
    );
    expect(selfMail.Text).toContain(selfUrl);
    const mailbox = await employee.newPage();
    await mailbox.goto(mailOrigin);
    await mailbox.getByText(assigned, { exact: true }).click();
    await expect(
      mailbox.getByText('Open your assessment in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await mailbox.screenshot({
      path: info.outputPath('assessment-assigned-email.png'),
      animations: 'disabled',
    });
    await mailbox.close();

    await selfNotice.getByRole('button', { name: 'Mark as read', exact: true }).click();
    await expect(selfNotice.getByText('Read', { exact: true })).toBeVisible();
    await selfLink.click();
    await expectScreen(
      employeePage,
      selfUrl,
      employeePage.getByRole('region', { name: 'My assessment', exact: true }),
    );
    await submit(employee, path, maintainer.userId, skill.slug);
    await employeePage.goto(noticesUrl);
    await expectScreen(employeePage, noticesUrl, noNotices(employeePage));

    await assessorPage.reload();
    const assessmentNotice = assessorPage
      .getByRole('listitem')
      .filter({ hasText: 'Independent assessment' });
    await expectScreen(
      assessorPage,
      noticesUrl,
      assessmentNotice.getByText(assigned, { exact: true }),
    );
    await expect(
      assessmentNotice.getByRole('link', { name: 'Resume assessment', exact: true }),
    ).toHaveAttribute('href', assessorUrl);
    const assessorMail = await readMail(
      assessorPage,
      'review-reader@example.test',
      /^Performance review assessment assigned$/,
    );
    expect(assessorMail.Text).toContain(assessorUrl);
    await assessorPage.screenshot({
      path: info.outputPath('independent-assessment-notification.png'),
      animations: 'disabled',
    });

    await submit(assessor, path, reader.userId, skill.slug);
    await assessorPage.reload();
    await expectScreen(assessorPage, noticesUrl, noNotices(assessorPage));
    const forReturn = await body<Review>(await hr.request.get(path));
    await body(
      await hr.request.post(path + '/returns', {
        headers: auth,
        data: {
          expectedVersion: forReturn.version,
          participantIds: [assessorId],
          skillSlugs: [skill.slug],
          reason: 'Clarify the service recovery evidence.',
        },
      }),
    );
    await assessorPage.reload();
    const returned = 'Performance review assessment returned';
    await expectScreen(
      assessorPage,
      noticesUrl,
      assessmentNotice.getByText(returned, { exact: true }),
    );
    await expect(assessmentNotice.getByText('Unread', { exact: true })).toBeVisible();
    const revisionMail = await readMail(
      assessorPage,
      'review-reader@example.test',
      /^Performance review assessment returned$/,
    );
    expect(revisionMail.Text).toContain(assessorUrl);
    expect(revisionMail.Text).not.toContain('Clarify the service recovery evidence.');
    await assessorPage.screenshot({
      path: info.outputPath('assessment-returned-notification.png'),
      animations: 'disabled',
    });
    await submit(assessor, path, reader.userId, skill.slug);
    const hrNotices = await hr.newPage();
    await hrNotices.goto(noticesUrl);
    const consolidation = hrNotices.getByText('Performance review needs consolidation', {
      exact: true,
    });
    await expectScreen(hrNotices, noticesUrl, consolidation);
    const workUrl = reviewUrl + '?section=result';
    const toResult = (page: Page) =>
      page.getByRole('link', { name: 'Open review result', exact: true });
    await expect(toResult(hrNotices)).toHaveAttribute('href', workUrl);
    const consolidateMail = await readMail(
      hrNotices,
      'review-owner@example.test',
      /^Performance review needs consolidation$/,
    );
    expect(consolidateMail.Text).toContain(workUrl);
    await hrNotices.screenshot({
      path: info.outputPath('review-consolidation-notification.png'),
      animations: 'disabled',
    });

    const current = await body<Review>(await hr.request.get(path));
    const combined = 'The approved findings cover service recovery and follow-through.';
    const saved = await body<Review>(
      await hr.request.put(path + '/consolidation', {
        headers: auth,
        data: {
          expectedReviewVersion: current.version,
          expectedVersion: current.consolidation!.version,
          content: {
            overallConclusion: combined,
            skills: [
              {
                skillSlug: skill.slug,
                outcome: 'Demonstrated',
                levelKey: 'basic',
                narrative: 'The submitted evidence demonstrated the recovery checklist.',
                assessedPointKeys: ['practice'],
                deferralReason: '',
                levelDecision: 'Retain',
              },
            ],
          },
        },
      }),
    );
    const requested = await body<Review>(
      await hr.request.post(path + '/consolidation/submit', {
        headers: auth,
        data: {
          expectedReviewVersion: saved.version,
          expectedVersion: saved.consolidation!.version,
        },
      }),
    );
    await hrNotices.reload();
    await expectScreen(hrNotices, noticesUrl, noNotices(hrNotices));
    await employeePage.reload();
    await expectScreen(employeePage, noticesUrl, noNotices(employeePage));

    await assessorPage.reload();
    const approval = assessorPage.getByText('Performance review needs approval', { exact: true });
    await expectScreen(assessorPage, noticesUrl, approval);
    const approvalMail = await readMail(
      assessorPage,
      'review-reader@example.test',
      /^Performance review needs approval$/,
    );
    expect(approvalMail.Text).toContain(workUrl);
    expect(approvalMail.Text).not.toContain(combined);
    await assessorPage.screenshot({
      path: info.outputPath('review-approval-notification.png'),
      animations: 'disabled',
    });
    await toResult(assessorPage).click();
    const resultTab = (page: Page) => page.getByRole('tab', { name: 'Result', exact: true });
    await expectScreen(assessorPage, workUrl, resultTab(assessorPage));
    await expect(resultTab(assessorPage)).toHaveAttribute('aria-selected', 'true');

    await body<Review>(
      await assessor.request.post(path + '/decision', {
        headers: await headers(assessor),
        data: {
          expectedVersion: requested.version,
          consolidationVersion: requested.consolidation!.version,
          approve: true,
          reason: '',
        },
      }),
    );
    await assessorPage.goto(noticesUrl);
    await expectScreen(assessorPage, noticesUrl, noNotices(assessorPage));
    await employeePage.reload();
    const released = employeePage.getByText('Performance review result released', { exact: true });
    await expectScreen(employeePage, noticesUrl, released);
    const resultMail = await readMail(
      employeePage,
      'review-maintainer@example.test',
      /^Performance review result released$/,
    );
    expect(resultMail.Text).toContain(workUrl);
    expect(resultMail.Text).not.toContain(combined);
    await employeePage.screenshot({
      path: info.outputPath('review-result-released-notification.png'),
      animations: 'disabled',
    });

    const resultMailbox = await employee.newPage();
    await resultMailbox.goto(mailOrigin);
    await resultMailbox.getByText('Performance review result released', { exact: true }).click();
    await expect(
      resultMailbox.getByText('Open your review result in Umbrine:', { exact: false }).first(),
    ).toBeVisible();
    await resultMailbox.screenshot({
      path: info.outputPath('review-result-released-email.png'),
      animations: 'disabled',
    });
    await resultMailbox.close();

    await toResult(employeePage).click();
    await expectScreen(employeePage, workUrl, resultTab(employeePage));
    await expect(resultTab(employeePage)).toHaveAttribute('aria-selected', 'true');
    await expect(employeePage.getByText(combined, { exact: true })).toBeVisible();
  } finally {
    await Promise.all(contexts.map((context) => context.close()));
    await rm(directory, { recursive: true, force: true });
  }
});
