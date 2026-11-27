import { execFile } from 'node:child_process';
import { readFile, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { promisify } from 'node:util';
import type { components } from '../../../packages/api-client/src/generated/api';
import {
  browserFixtureDirectory,
  growthOrigin,
  hiringOrigin,
  organizationOrigin,
  personnelOrigin,
} from '../environment';
import { newAppContext, test, expect, type APIResponse, type BrowserContext } from '../fixtures';
import { expectNoHorizontalOverflow } from '../layout';
import { chooseOption, expectSaved, expectScreen, openPopup } from '../readiness';

const execute = promisify(execFile);
type Schema = components['schemas'];

async function body<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function createSkill(
  hr: BrowserContext,
  api: string,
  headers: Record<string, string>,
  name: string,
) {
  const collection = api + '/growth/skills';
  let skill = await body<Schema['SkillDetail']>(await hr.request.post(collection, { headers }));
  skill = await body<Schema['SkillDetail']>(
    await hr.request.put(`${collection}/${skill.slug}/draft`, {
      headers,
      data: {
        expectedVersion: skill.version,
        content: {
          name,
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
                { key: 'practice', description: 'Demonstrate the skill.', requiredXp: null },
              ],
            },
          ],
        },
      },
    }),
  );
  return body<Schema['SkillDetail']>(
    await hr.request.post(`${collection}/${skill.slug}/publish`, {
      headers,
      data: { expectedVersion: skill.version },
    }),
  );
}

const privateFeedback = 'Private feedback from the earlier review';
const priorContributionLabel = /Deployment rollback · Prior assessor contribution · revision 1/;

async function closePriorReview({
  hr,
  assessor,
  collection,
  headers,
  personSlug,
  skillSlug,
  hrUserId,
  assessorUserId,
}: {
  hr: BrowserContext;
  assessor: BrowserContext;
  collection: string;
  headers: Record<string, string>;
  personSlug: string;
  skillSlug: string;
  hrUserId: string;
  assessorUserId: string;
}) {
  type Review = Schema['PerformanceReviewDetail'];
  let review = await body<Review>(
    await hr.request.post(collection, {
      headers,
      data: { personSlug },
    }),
  );
  const url = `${collection}/${review.id}`;
  review = await body<Review>(
    await hr.request.put(url + '/preparation', {
      headers,
      data: {
        expectedVersion: review.version,
        content: {
          ...review.preparation,
          title: 'Earlier performance review',
          consolidatorUserId: hrUserId,
          approverUserId: hrUserId,
          stages: [
            {
              key: 'assessment',
              name: 'Assessment',
              participants: [{ userId: assessorUserId, required: true }],
            },
          ],
          skills: [{ skillSlug, revision: 1, targetLevelKey: 'basic', pointKeys: [] }],
        },
      },
    }),
  );
  await body<Review>(
    await hr.request.post(url + '/initiate', {
      headers,
      data: { expectedVersion: review.version },
    }),
  );

  const assessorSession = await body<{ csrfToken: string }>(
    await assessor.request.get(growthOrigin + '/api/session'),
  );
  const contributionHeaders = { 'X-CSRF-TOKEN': assessorSession.csrfToken };
  review = await body<Review>(await assessor.request.get(url));
  const participant = review.participants.find((item) => item.person.userId === assessorUserId)!;
  const contribution = `${url}/participants/${participant.id}`;
  const content: Schema['ReviewContributionContent'] = {
    skills: [
      {
        skillSlug,
        outcome: 'Demonstrated',
        levelKey: 'basic',
        narrative: privateFeedback,
        assessedPointKeys: ['practice'],
        deferralReason: '',
        levelDecision: 'Retain',
      },
    ],
    overallConclusion: privateFeedback,
  };
  review = await body<Review>(
    await assessor.request.put(contribution + '/draft', {
      headers: contributionHeaders,
      data: { expectedVersion: participant.version, content },
    }),
  );
  await body<Review>(
    await assessor.request.post(contribution + '/submit', {
      headers: contributionHeaders,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.participants.find((item) => item.id === participant.id)!.version,
      },
    }),
  );

  review = await body<Review>(await hr.request.get(url));
  review = await body<Review>(
    await hr.request.put(url + '/consolidation', {
      headers,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.consolidation!.version,
        content,
      },
    }),
  );
  review = await body<Review>(
    await hr.request.post(url + '/consolidation/submit', {
      headers,
      data: {
        expectedReviewVersion: review.version,
        expectedVersion: review.consolidation!.version,
      },
    }),
  );
  const closed = await body<Review>(
    await hr.request.post(url + '/decision', {
      headers,
      data: {
        expectedVersion: review.version,
        consolidationVersion: review.consolidation!.version,
        approve: true,
        reason: '',
      },
    }),
  );
  expect(closed.state).toBe('Closed');
  return closed.id;
}

test('An assessor shares prior evidence and HR sees matching coverage on a draft review @smoke', async ({
  browser,
}, info) => {
  test.setTimeout(180000);
  const stamp = Date.now();
  const directory = browserFixtureDirectory('assessor-capabilities', stamp);
  try {
    await execute('node', ['eng/browser-review/setup.mjs'], {
      env: {
        ...process.env,
        UMBRINE_REVIEW_OUTPUT_DIRECTORY: directory,
        UMBRINE_REVIEW_FIXTURE_PORTAL: 'growth',
        UMBRINE_REVIEW_ORGANIZATION_NAME: `Assessment planning ${stamp.toString(36)}`,
        UMBRINE_REVIEW_ORGANIZATION_ORIGIN: organizationOrigin,
        UMBRINE_REVIEW_PERSONNEL_ORIGIN: personnelOrigin,
        UMBRINE_REVIEW_HIRING_ORIGIN: hiringOrigin,
        UMBRINE_REVIEW_GROWTH_ORIGIN: growthOrigin,
        UMBRINE_REVIEW_IDENTITY_ORIGIN: process.env.UMBRINE_E2E_IDENTITY_ORIGIN,
      },
    });
    const ready = JSON.parse(await readFile(join(directory, 'ready.json'), 'utf8')) as {
      organizationSlug: string;
      sessions: Record<string, { path: string; userId: string }>;
    };
    const viewport = { width: 1440, height: 1000 };
    const assessor = await newAppContext(browser, {
      storageState: ready.sessions.maintainer.path,
      viewport,
    });
    const hr = await newAppContext(browser, { storageState: ready.sessions.owner.path, viewport });
    try {
      const root = `/organizations/${ready.organizationSlug}`;
      const api = growthOrigin + '/api' + root;
      const session = await body<{ csrfToken: string }>(
        await hr.request.get(growthOrigin + '/api/session'),
      );
      const headers = { 'X-CSRF-TOKEN': session.csrfToken };
      const people = api + '/personnel/people';
      const employee = (await body<Schema['PersonSummary'][]>(await hr.request.get(people))).find(
        (person) => person.displayName === 'Review Morgan Engineer',
      )!;
      await body(
        await hr.request.put(`${people}/${employee.slug}/responsible-hr`, {
          headers,
          data: {
            userId: ready.sessions.owner.userId,
            isAssigned: true,
            expectedVersion: employee.version,
          },
        }),
      );

      const direct = await createSkill(hr, api, headers, 'Deployment rollback');
      const tagged = await createSkill(hr, api, headers, 'Kubernetes cluster recovery');
      const unmatched = await createSkill(hr, api, headers, 'Incident communications');
      const tag = await body<Schema['SkillTag']>(
        await hr.request.post(api + '/growth/tags', {
          headers,
          data: { name: 'Platform operations', group: 'Discipline' },
        }),
      );
      await body(
        await hr.request.put(`${api}/growth/skills/${tagged.slug}/tags`, {
          headers,
          data: { expectedVersion: tagged.version, tagIds: [tag.id] },
        }),
      );

      const sourceReviewId = await closePriorReview({
        hr,
        assessor,
        collection: api + '/growth/performance-reviews',
        headers,
        personSlug: employee.slug,
        skillSlug: direct.slug,
        hrUserId: ready.sessions.owner.userId,
        assessorUserId: ready.sessions.maintainer.userId,
      });

      const ownPage = await assessor.newPage();
      const framework = growthOrigin + root + '/skills';
      await ownPage.goto(framework);
      await expectScreen(
        ownPage,
        framework,
        ownPage.getByRole('heading', { name: 'Skills', exact: true }),
      );
      await openPopup(
        ownPage.getByRole('button', { name: 'Open navigation', exact: true, includeHidden: true }),
        ownPage.getByRole('dialog'),
      );
      await ownPage
        .getByRole('navigation', { name: 'Growth', exact: true })
        .getByRole('link', { name: 'My assessment capabilities', exact: true })
        .click();
      const profile = growthOrigin + root + '/assessor-capabilities';
      const skill = ownPage.getByRole('combobox', { name: 'Add a skill', exact: true });
      await expectScreen(ownPage, profile, skill);
      await openPopup(skill, ownPage.getByRole('listbox'));
      await chooseOption(
        skill,
        ownPage.getByRole('option', { name: 'Deployment rollback', exact: true }),
      );
      const tagPicker = ownPage.getByRole('combobox', { name: 'Add a tagged area', exact: true });
      await openPopup(tagPicker, ownPage.getByRole('listbox'));
      await chooseOption(
        tagPicker,
        ownPage.getByRole('option', { name: 'Platform operations · Discipline', exact: true }),
      );
      const evidence = ownPage.getByRole('combobox', { name: 'Add evidence', exact: true });
      await openPopup(evidence, ownPage.getByRole('listbox'));
      await chooseOption(evidence, ownPage.getByRole('option', { name: priorContributionLabel }));
      const ownerSource = ownPage.getByRole('link', { name: priorContributionLabel });
      await expect(ownerSource).toHaveAttribute('href', new RegExp(`${sourceReviewId}$`));
      await ownPage.getByRole('button', { name: 'Save capabilities', exact: true }).click();
      await expectSaved(ownPage);
      await expectNoHorizontalOverflow(ownPage);
      await ownPage.screenshot({
        path: info.outputPath('01-assessor-declarations.png'),
        fullPage: true,
        animations: 'disabled',
      });
      await ownPage.close();

      let review = await body<Schema['PerformanceReviewDetail']>(
        await hr.request.post(api + '/growth/performance-reviews', {
          headers,
          data: { personSlug: employee.slug },
        }),
      );
      const reviewApi = `${api}/growth/performance-reviews/${review.id}`;
      const title = 'Platform engineering review';
      review = await body<Schema['PerformanceReviewDetail']>(
        await hr.request.put(reviewApi + '/preparation', {
          headers,
          data: {
            expectedVersion: review.version,
            content: {
              ...review.preparation,
              title,
              stages: [{ key: 'assessment', name: 'Assessment', participants: [] }],
              skills: [direct, tagged, unmatched].map((definition) => ({
                skillSlug: definition.slug,
                revision: 1,
                targetLevelKey: 'basic',
                pointKeys: [],
              })),
            },
          },
        }),
      );

      const hrPage = await hr.newPage();
      const reviewUrl = `${growthOrigin}${root}/performance-reviews/${review.id}`;
      await hrPage.goto(reviewUrl);
      await expectScreen(
        hrPage,
        reviewUrl,
        hrPage.getByRole('heading', { name: title, exact: true }),
      );
      await hrPage.getByRole('tab', { name: 'Setup', exact: true }).click();
      const coverage = hrPage.getByRole('region', {
        name: 'Declared assessor coverage',
        exact: true,
      });
      await expect(coverage.getByText('0 of 3 skills covered', { exact: true })).toBeVisible();
      const participants = hrPage.getByRole('table', {
        name: 'Participants and responsibilities',
        exact: true,
      });
      const suggested = participants.getByRole('row').filter({ hasText: 'Browser Maintainer' });
      await expect(
        suggested.getByText(
          'Declared assessment: Deployment rollback, Kubernetes cluster recovery',
        ),
      ).toBeVisible();
      await expect(
        suggested.getByRole('checkbox', { name: 'Assessment: Browser Maintainer', exact: true }),
      ).not.toBeChecked();
      await suggested
        .getByRole('checkbox', { name: 'Assessment: Browser Maintainer', exact: true })
        .check();
      await expectSaved(hrPage);
      await expect(coverage.getByText('2 of 3 skills covered', { exact: true })).toBeVisible();
      await expect(
        coverage
          .getByRole('listitem')
          .filter({ hasText: 'Incident communications' })
          .getByText('No selected assessor declared this area', { exact: true }),
      ).toBeVisible();
      await expect(
        coverage
          .getByRole('listitem')
          .filter({ hasText: 'Kubernetes cluster recovery' })
          .getByText('Browser Maintainer', { exact: true }),
      ).toBeVisible();
      await suggested.getByText('Shared evidence (1)', { exact: true }).click();
      await expect(suggested.getByText(priorContributionLabel)).toBeVisible();
      await expect(suggested.getByText(privateFeedback)).toHaveCount(0);
      await expect(suggested.getByRole('link', { name: priorContributionLabel })).toHaveCount(0);
      await expectNoHorizontalOverflow(hrPage);
      await hrPage.screenshot({
        path: info.outputPath('02-hr-assessor-coverage.png'),
        fullPage: true,
        animations: 'disabled',
      });
      await coverage.screenshot({
        path: info.outputPath('04-coverage-detail.png'),
        animations: 'disabled',
      });
      await participants.screenshot({
        path: info.outputPath('05-hr-shared-evidence.png'),
        animations: 'disabled',
      });
      await hrPage.setViewportSize({ width: 390, height: 844 });
      await hrPage.reload();
      await expectScreen(
        hrPage,
        reviewUrl,
        hrPage.getByRole('heading', { name: title, exact: true }),
      );
      await hrPage.getByRole('tab', { name: 'Setup', exact: true }).click();
      await expect(coverage.getByText('2 of 3 skills covered', { exact: true })).toBeVisible();
      const assessorCard = hrPage.getByRole('article', { name: 'Browser Maintainer', exact: true });
      await assessorCard.getByText('Shared evidence (1)', { exact: true }).click();
      await expect(assessorCard.getByText(priorContributionLabel)).toBeVisible();
      await expectNoHorizontalOverflow(hrPage);
      await hrPage.screenshot({
        path: info.outputPath('03-hr-coverage-mobile.png'),
        fullPage: true,
        animations: 'disabled',
      });
    } finally {
      await Promise.all([hr.close(), assessor.close()]);
    }
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
});
