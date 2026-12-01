import type { components } from '../../../packages/api-client/src/generated/api';
import { employeeOrigin, hiringOrigin, personnelOrigin } from '../environment';
import {
  expect,
  test,
  type APIResponse,
  type BrowserContext,
  type Locator,
  type Page,
} from '../fixtures';
import { expectScreen, openPopup } from '../readiness';

type Schema = components['schemas'];

async function data<T>(response: APIResponse): Promise<T> {
  expect(response.ok(), await response.text()).toBe(true);
  return response.json() as Promise<T>;
}

async function headers(context: BrowserContext) {
  const session = await data<{ csrfToken: string }>(
    await context.request.get(hiringOrigin + '/api/session'),
  );
  return { 'X-CSRF-TOKEN': session.csrfToken };
}

export async function holdForRecording() {
  if (process.env.UMBRINE_E2E_RECORD_VIDEO === '1')
    await new Promise((resolve) => setTimeout(resolve, 800));
}

export async function markRecordedClicks(context: BrowserContext) {
  if (process.env.UMBRINE_E2E_RECORD_VIDEO !== '1') return;
  await context.addInitScript(() => {
    document.addEventListener(
      'pointerdown',
      (event) => {
        const mark = document.createElement('div');
        mark.setAttribute('aria-hidden', 'true');
        Object.assign(mark.style, {
          position: 'fixed',
          left: event.clientX - 14 + 'px',
          top: event.clientY - 14 + 'px',
          width: '28px',
          height: '28px',
          border: '3px solid #0ea5e9',
          borderRadius: '100%',
          zIndex: '2147483647',
          pointerEvents: 'none',
          background: '#0ea5e930',
        });
        document.documentElement.append(mark);
        window.setTimeout(() => mark.remove(), 650);
      },
      true,
    );
  });
}

async function click(control: Locator) {
  await expect(control).toBeVisible();
  await holdForRecording();
  await control.click();
  await holdForRecording();
}

async function action(page: Page, label: string, edit?: (dialog: Locator) => Promise<void>) {
  await click(page.getByRole('button', { name: label, exact: true }));
  const dialog = page.getByRole('dialog', { name: label, exact: true });
  await expect(dialog).toBeVisible();
  if (edit) await edit(dialog);
  await click(dialog.getByRole('button', { name: label, exact: true }));
  await expect(dialog).toBeHidden();
}

export async function recordHiringToEmployment({
  recruiter,
  assessor,
  approver,
  personnel,
  organizationSlug,
  personSlug,
  candidateName = 'Review Alex Mentor',
  joiningOn = '2026-09-01',
  verifyScopedRecovery = false,
  onOnboardingHandoff,
  onTechnicalAssessmentPublished,
  assessorId,
  approverId,
}: {
  recruiter: BrowserContext;
  assessor: BrowserContext;
  approver: BrowserContext;
  personnel: BrowserContext;
  organizationSlug: string;
  personSlug?: string;
  candidateName?: string;
  joiningOn?: string;
  verifyScopedRecovery?: boolean;
  onOnboardingHandoff?: (page: Page, link: Locator) => Promise<void>;
  onTechnicalAssessmentPublished?: (page: Page, summary: string) => Promise<void>;
  assessorId: string;
  approverId: string;
}) {
  const root = '/organizations/' + organizationSlug;
  const api = hiringOrigin + '/api' + root;
  const hiring = api + '/hiring';
  const grants = await headers(recruiter);
  const invitation = await data<{ token: string }>(
    await recruiter.request.post(api + '/invitations', {
      headers: grants,
      data: { email: 'review-outsider@example.test' },
    }),
  );
  const approverHeaders = await headers(approver);
  await data(
    await approver.request.post(
      hiringOrigin + '/api/invitations/' + encodeURIComponent(invitation.token) + '/accept',
      { headers: approverHeaders },
    ),
  );
  for (const permission of [
    'hiring.candidates.view',
    'hiring.openings.view',
    'hiring.considerations.view',
    'hiring.considerations.decide',
  ]) {
    await data(
      await recruiter.request.put(`${api}/business-grants/${approverId}`, {
        headers: grants,
        data: { permission, isGranted: true, expectedVersion: 0 },
      }),
    );
  }

  async function setApproverCandidateAccess(isGranted: boolean, expectedVersion: number) {
    await data(
      await recruiter.request.put(`${api}/business-grants/${approverId}`, {
        headers: grants,
        data: { permission: 'hiring.candidates.view', isGranted, expectedVersion },
      }),
    );
  }

  async function createInterviewer(displayName: string, userId: string) {
    let person = await data<Schema['PersonDetail']>(
      await recruiter.request.post(api + '/personnel/people', {
        headers: grants,
        data: { displayName, contactEmail: null },
      }),
    );
    person = await data<Schema['PersonDetail']>(
      await recruiter.request.post(`${api}/personnel/people/${person.slug}/apply`, {
        headers: grants,
        data: { expectedVersion: person.version },
      }),
    );
    return data<Schema['PersonDetail']>(
      await recruiter.request.put(`${api}/personnel/people/${person.slug}/account`, {
        headers: grants,
        data: { expectedVersion: person.version, userId },
      }),
    );
  }

  await createInterviewer('Developer interviewer', assessorId);
  await createInterviewer('PM interviewer', approverId);
  let opening = await data<Schema['OpeningDetail']>(
    await recruiter.request.post(hiring + '/openings', { headers: grants }),
  );
  opening = await data<Schema['OpeningDetail']>(
    await recruiter.request.put(`${hiring}/openings/${opening.slug}/draft`, {
      headers: grants,
      data: {
        expectedVersion: opening.version,
        expectedSourceVersion: opening.sourceVersion,
        content: { ...opening.draft, name: 'Backend engineer' },
      },
    }),
  );
  const applicant = await data<Schema['ConsiderationDetail']>(
    await recruiter.request.post(hiring + '/considerations/register-candidate', {
      headers: grants,
      data: {
        openingSlug: opening.slug,
        profile: {
          name: candidateName,
          email: 'walkthrough@example.test',
          externalReference: 'APP-42',
          externalSystem: 'Walkthrough ATS',
        },
        sources: {
          cvText: 'Built internal APIs and supported production rollback.',
          backgroundNotes: '',
        },
        includeBackgroundNotes: false,
      },
    }),
  );
  const candidateApi = `${hiring}/considerations/${applicant.slug}`;
  const candidateUrl = `${hiringOrigin}${root}/considerations/${applicant.slug}?tab=pipeline`;
  const intake = personnelOrigin + '/api' + root + '/personnel/confirmed-hires';
  const recordings = new Map<Page, string>();
  const openView = async (context: BrowserContext, name: string) => {
    const page = await context.newPage();
    recordings.set(page, name);
    return page;
  };
  const closeView = async (page: Page) => {
    const name = recordings.get(page);
    const video = page.video();
    await page.close();
    recordings.delete(page);
    if (video && name) {
      await video.saveAs(test.info().outputPath('walkthrough', name + '.webm'));
      await video.delete();
    }
  };
  const recruiterPage = await openView(recruiter, '01-recruiter');
  let restoreRecruiterPermissions: (() => Promise<void>) | undefined;
  try {
    await recruiterPage.goto(`${hiringOrigin}${root}/openings/${opening.slug}`);
    await expect(recruiterPage.getByRole('tab', { name: 'Workflow', exact: true })).toHaveAttribute(
      'aria-selected',
      'true',
    );
    await expect(
      recruiterPage.getByRole('combobox', { name: 'Workflow template', exact: true }),
    ).toBeVisible();
    await click(recruiterPage.getByRole('button', { name: 'New workflow template', exact: true }));
    const technical = recruiterPage.getByRole('group', { name: 'Technical and PM', exact: true });
    await click(technical.getByRole('button', { name: 'Add required approver', exact: true }));
    await technical
      .getByRole('textbox', { name: 'Approver responsibility 2', exact: true })
      .fill('Recruiter sign-off');
    await click(
      recruiterPage.getByRole('button', { name: 'Publish and use on this Opening', exact: true }),
    );
    await expect(
      recruiterPage.getByText('Technical and PM', { exact: true }).first(),
    ).toBeVisible();
    await click(recruiterPage.getByRole('tab', { name: 'Candidates', exact: true }));
    await click(recruiterPage.getByRole('link', { name: candidateName, exact: true }));
    const location = recruiterPage.getByRole('navigation', { name: 'Location', exact: true });
    await expect(location.getByRole('link', { name: 'Openings', exact: true })).toBeVisible();
    await expect(
      location.getByRole('link', { name: 'Backend engineer', exact: true }),
    ).toBeVisible();
    await expect(location.getByText(candidateName, { exact: true })).toBeVisible();
    await click(recruiterPage.getByRole('tab', { name: 'Workflow', exact: true }));
    await click(
      recruiterPage.getByRole('button', { name: 'Start application review', exact: true }),
    );
    await click(recruiterPage.getByRole('button', { name: 'Proceed to interview', exact: true }));
    const screeningDecision = recruiterPage.getByRole('alertdialog', {
      name: 'Proceed to interview',
      exact: true,
    });
    await screeningDecision
      .getByRole('textbox', { name: 'Decision reason', exact: true })
      .fill('Verify production support experience.');
    await click(screeningDecision.getByRole('button', { name: 'Record decision', exact: true }));
    await expect(screeningDecision).toBeHidden();
    await click(recruiterPage.getByRole('tab', { name: 'Workflow', exact: true }));
    await action(recruiterPage, 'Advance to next stage');
    for (const [stagePosition, label] of [
      'Recruiter screening',
      'Technical and PM',
      'Management interview',
    ].entries()) {
      const activityKey = (stagePosition + 1) * 10 + 1;
      await click(recruiterPage.getByRole('button', { name: 'Prepare interview', exact: true }));
      const activity = recruiterPage.getByRole('dialog', { name: label, exact: true });
      if (stagePosition === 0) {
        await click(
          activity.getByRole('button', { name: 'Set up the interviewer pool here', exact: true }),
        );
        await click(
          activity.getByRole('button', {
            name: 'Register people and add them to this Opening',
            exact: true,
          }),
        );
        const registerPeople = recruiterPage.getByRole('dialog', {
          name: 'Register people and add them to this Opening',
          exact: true,
        });
        for (const name of ['Developer interviewer', 'PM interviewer']) {
          await registerPeople
            .getByRole('combobox', { name: 'Personnel record', exact: true })
            .fill(name);
          await click(recruiterPage.getByRole('option', { name: new RegExp(name) }));
        }
        await click(
          registerPeople.getByRole('button', {
            name: 'Register people and add them to this Opening',
            exact: true,
          }),
        );
        await expect(registerPeople).toBeHidden();
        await click(
          activity.getByRole('button', { name: 'Hide interviewer pool setup', exact: true }),
        );
      }
      const prepApi = candidateApi + '/interview-preparation?activityKey=' + activityKey;
      const prep = await data<Schema['InterviewPreparationDetail']>(
        await recruiter.request.get(prepApi),
      );
      for (const { section } of prep.sections) {
        const name = section.title === 'PM' ? 'PM interviewer' : 'Developer interviewer';
        await activity
          .getByRole('region', { name: section.title, exact: true })
          .getByRole('checkbox', { name: new RegExp(name) })
          .check();
      }
      await click(activity.getByRole('button', { name: 'Save preparation', exact: true }));
      await activity
        .getByRole('textbox', { name: 'Shared interview context', exact: true })
        .fill('Verify the reported production experience.');
      await click(activity.getByRole('button', { name: 'Start and share interview', exact: true }));
      await expect(
        recruiterPage.getByRole('button', { name: 'Interview actions', exact: true }),
      ).toBeVisible();
      const sessionSlug = new URL(recruiterPage.url()).pathname.split('/').at(-1)!;
      const sessionApi = hiring + '/interviews/' + sessionSlug;
      const pipeline = await data<Schema['HiringPipelineDetail']>(
        await recruiter.request.get(candidateApi + '/pipeline'),
      );
      expect(pipeline.assessments).toHaveLength(1);
      expect(pipeline.assessments[0].sessionSlug).toBe(sessionSlug);
      expect(pipeline.assessments[0].assessorIds).toEqual(
        label === 'Technical and PM'
          ? expect.arrayContaining([assessorId, approverId])
          : [assessorId],
      );
      await click(recruiterPage.getByRole('button', { name: 'Interview actions', exact: true }));
      await click(
        recruiterPage.getByRole('menuitem', { name: 'Return to candidate workflow', exact: true }),
      );
      const assignment = recruiterPage.getByRole('dialog', {
        name: 'Assign stage participants',
        exact: true,
      });
      const approvalRole = ['Screening approver', 'Assessment approver', 'Hiring approver'][
        stagePosition
      ];
      const recoverApprover = verifyScopedRecovery && label === 'Technical and PM';
      if (recoverApprover) await setApproverCandidateAccess(false, 1);
      async function saveAssignments() {
        await click(
          recruiterPage.getByRole('button', { name: 'Assign stage participants', exact: true }),
        );
        await click(assignment.getByRole('combobox', { name: approvalRole, exact: true }));
        await click(recruiterPage.getByRole('option', { name: 'Browser Outsider', exact: true }));
        if (recoverApprover)
          await expect(
            assignment.getByText('Browser Outsider needs Hiring case access.', {
              exact: false,
            }),
          ).toBeVisible();
        if (label === 'Technical and PM') {
          await click(
            assignment.getByRole('combobox', { name: 'Recruiter sign-off', exact: true }),
          );
          await click(recruiterPage.getByRole('option', { name: 'Browser Owner', exact: true }));
        }
        await assignment
          .getByRole('textbox', { name: 'Reason or decision notes', exact: true })
          .fill('Assign progression approvers.');
        const [response] = await Promise.all([
          recruiterPage.waitForResponse(
            (reply) =>
              reply.url() === candidateApi + '/pipeline/assignment' &&
              reply.request().method() === 'PUT',
          ),
          click(assignment.getByRole('button', { name: 'Save assignments', exact: true })),
        ]);
        return response;
      }

      // Returning from the interview can race with the hiring projection's latest version.
      let saved = await saveAssignments();
      if (saved.status() === 409) {
        await recruiterPage.reload();
        saved = await saveAssignments();
      }
      expect(saved.ok(), await saved.text()).toBe(true);
      await expect(assignment).toBeHidden();
      if (recoverApprover)
        await expect(
          recruiterPage.getByText('Needs Hiring case access', { exact: true }),
        ).toBeVisible();
      const reportUrl = `${hiringOrigin}${root}/interviews/${sessionSlug}/report`;
      const interviewerPage = await openView(assessor, `02-${stagePosition + 1}-assessor`);
      await interviewerPage.goto(reportUrl.replace(/\/report$/, ''));
      if (label === 'Technical and PM') {
        await expect(
          interviewerPage.getByText('Ask how rollback success was measured.', { exact: true }),
        ).toBeVisible();
        await expect(
          interviewerPage.getByRole('button', { name: 'Developer', exact: false }).first(),
        ).toBeVisible();
      }
      await interviewerPage.goto(reportUrl);
      if (recoverApprover)
        await expect(
          interviewerPage.getByText(
            'Other assessors can read it after all required assessments for the stage are published.',
            { exact: false },
          ),
        ).toBeVisible();
      await click(
        interviewerPage.getByRole('combobox', { name: 'My overall recommendation', exact: true }),
      );
      await click(interviewerPage.getByRole('option', { name: 'Yes', exact: true }));
      const summary = `${label}: confirmed the candidate can describe a rollback and its trade-offs.`;
      await interviewerPage
        .getByRole('textbox', { name: 'Assessment summary', exact: true })
        .fill(summary);
      await expect
        .poll(
          async () =>
            (
              await data<Schema['InterviewReportDetail']>(
                await assessor.request.get(sessionApi + '/report'),
              )
            ).content.summary,
        )
        .toBe(summary);
      await click(interviewerPage.getByRole('button', { name: 'Publish assessment', exact: true }));
      await expect(
        interviewerPage.getByRole('region', { name: 'Published assessment', exact: true }),
      ).toBeVisible();
      if (label === 'Technical and PM')
        await onTechnicalAssessmentPublished?.(interviewerPage, summary);
      await closeView(interviewerPage);
      const approverPage = await openView(approver, `04-${stagePosition + 1}-approver`);
      if (label === 'Technical and PM') {
        await approverPage.goto(candidateUrl);
        await expect(approverPage.getByText(summary)).toHaveCount(0);
        const pmPage = await openView(approver, '03-pm-assessment');
        await pmPage.goto(reportUrl.replace(/\/report$/, ''));
        await expect(
          pmPage.getByText('Ask how rollback success was measured.', { exact: true }),
        ).toBeVisible();
        await click(pmPage.getByRole('button', { name: 'PM', exact: false }).first());
        await pmPage.goto(reportUrl);
        const peerList = await data<{ items: unknown[] }>(
          await approver.request.get(sessionApi + '/report/published'),
        );
        expect(peerList.items).toHaveLength(0);
        if (recoverApprover) {
          await click(pmPage.getByRole('tab', { name: 'Published assessments', exact: true }));
          await expect(
            pmPage.getByText('Waiting for the required stage assessments.', { exact: false }),
          ).toBeVisible();
          await click(pmPage.getByRole('tab', { name: 'Draft', exact: true }));
          await expect(
            pmPage.getByRole('link', { name: 'Return to candidate workflow', exact: true }),
          ).toBeHidden();
        } else {
          await expect(
            pmPage.getByRole('link', { name: 'Return to candidate workflow', exact: true }),
          ).toBeVisible();
        }
        await click(
          pmPage.getByRole('combobox', { name: 'My overall recommendation', exact: true }),
        );
        await click(pmPage.getByRole('option', { name: 'Yes', exact: true }));
        const pmSummary = 'PM assessment: explained how to prioritize rollback communication.';
        await pmPage
          .getByRole('textbox', { name: 'Assessment summary', exact: true })
          .fill(pmSummary);
        await expect
          .poll(
            async () =>
              (
                await data<Schema['InterviewReportDetail']>(
                  await approver.request.get(sessionApi + '/report'),
                )
              ).content.summary,
          )
          .toBe(pmSummary);
        await click(pmPage.getByRole('button', { name: 'Publish assessment', exact: true }));
        await expect(
          pmPage.getByRole('region', { name: 'Published assessment', exact: true }),
        ).toBeVisible();
        await onTechnicalAssessmentPublished?.(pmPage, pmSummary);
        const collected = await data<{ items: unknown[] }>(
          await approver.request.get(sessionApi + '/report/published'),
        );
        expect(collected.items).toHaveLength(2);
        await closeView(pmPage);
      }

      if (recoverApprover) {
        await expect(
          recruiterPage.getByText('Needs Hiring case access', { exact: true }),
        ).toBeVisible();
        await approverPage.goto(employeeOrigin + root + '/notifications');
        const notificationList = approverPage.getByRole('region', {
          name: 'Notification list',
          exact: true,
        });
        await expect(notificationList).toBeVisible();
        const notice = notificationList
          .getByRole('listitem')
          .filter({ hasText: 'Hiring decision requested' })
          .getByRole('link', { name: 'Open Hiring details', exact: true });
        await expect(notice).toHaveCount(0);
        await setApproverCandidateAccess(true, 2);
        await approverPage.reload();
        await expect(notice).toHaveAttribute('href', candidateUrl);
        await notice.click();
      } else {
        await approverPage.goto(candidateUrl);
      }
      await expect(approverPage.getByText(summary)).toBeVisible();
      if (verifyScopedRecovery) {
        const interviewLink = approverPage.getByRole('link', {
          name: 'Open interview',
          exact: true,
        });
        if (label === 'Technical and PM') {
          await expect(interviewLink).toHaveAttribute('href', root + '/interviews/' + sessionSlug);
        } else {
          await expect(
            approverPage.getByText('The interview workspace is shared separately.', {
              exact: false,
            }),
          ).toBeVisible();
          await expect(interviewLink).toHaveCount(0);
        }
        if (label === 'Recruiter screening') {
          const appEntry = await approver.newPage();
          const notifications = employeeOrigin + root + '/notifications';
          await appEntry.goto(notifications);
          const apps = appEntry.getByRole('button', {
            name: 'Apps',
            exact: true,
            includeHidden: true,
          });
          await expectScreen(
            appEntry,
            notifications,
            appEntry.getByRole('heading', { name: 'Notifications', exact: true }),
          );
          await openPopup(apps, appEntry.getByRole('menu'));
          await appEntry.getByRole('menuitem', { name: 'Hiring', exact: true }).click();
          await expectScreen(
            appEntry,
            hiringOrigin + root + '/candidates',
            appEntry.getByRole('heading', { name: 'Candidates', exact: true }),
          );
          await appEntry.close();
        }
      }
      await action(approverPage, 'Approve progression');
      await closeView(approverPage);
      await recruiterPage.goto(candidateUrl);
      if (label === 'Technical and PM') {
        await expect(recruiterPage.getByText('1 of 2 approvals', { exact: false })).toBeVisible();
        await expect(
          recruiterPage.getByRole('button', { name: 'Advance to next stage', exact: true }),
        ).toHaveCount(0);
        await action(recruiterPage, 'Approve progression');
      }
      if (label === 'Technical and PM') {
        await expect(
          recruiterPage.getByText('Ask how rollback success was measured.', { exact: true }),
        ).toBeVisible();
      }
      await action(
        recruiterPage,
        'Advance to next stage',
        label === 'Recruiter screening'
          ? (dialog) =>
              dialog
                .getByRole('textbox', { name: 'Notes for later stages (optional)', exact: true })
                .fill('Ask how rollback success was measured.')
          : undefined,
      );
    }

    await action(recruiterPage, 'Record offer sent', (dialog) =>
      dialog
        .getByRole('textbox', { name: 'External offer reference', exact: true })
        .fill('OFFER-42'),
    );
    await action(recruiterPage, 'Record offer accepted');
    if (verifyScopedRecovery) {
      const administration = await data<Schema['BusinessGrantAdministration']>(
        await recruiter.request.get(api + '/business-grants'),
      );
      const role = administration.roles.find((role) => role.name === 'Review maintainers')!;
      const rolePath = api + '/business-roles/' + role.slug;
      const setRolePermissions = async (
        permissions: string[],
        expectedVersion: Schema['BusinessRole']['version'],
      ) =>
        data<Schema['BusinessRole']>(
          await recruiter.request.put(rolePath, {
            headers: grants,
            data: { name: role.name, permissions, isActive: role.isActive, expectedVersion },
          }),
        );
      const scoped = await setRolePermissions(
        role.permissions.filter((permission) => permission !== 'personnel.people.manage'),
        role.version,
      );
      restoreRecruiterPermissions = async () => {
        await setRolePermissions(role.permissions, scoped.version);
      };

      expect((await recruiter.request.get(intake)).status()).toBe(403);
      expect((await personnel.request.get(candidateApi)).status()).toBe(403);
      await recruiterPage.reload();
    }

    await action(recruiterPage, 'Confirm hire', (dialog) =>
      dialog.getByLabel('Agreed employment start', { exact: true }).fill(joiningOn),
    );
    if (verifyScopedRecovery) {
      await expect(recruiterPage.getByText(/^Awaiting Personnel\./)).toBeVisible();
      const confirmed = await data<Schema['ConsiderationDetail']>(
        await recruiter.request.get(candidateApi),
      );
      const archived = await data<Schema['ConsiderationDetail']>(
        await recruiter.request.put(candidateApi + '/archive', {
          headers: grants,
          data: { isArchived: true, expectedVersion: confirmed.version },
        }),
      );
      await recruiterPage.reload();
      await expect(
        recruiterPage.getByText(/^Hiring needs to restore this consideration/),
      ).toBeVisible();
      const unavailable = await data<Schema['PagedResultOfHireEmploymentIntakeItem']>(
        await personnel.request.get(intake),
      );
      expect(unavailable.items).toHaveLength(0);

      await data<Schema['ConsiderationDetail']>(
        await recruiter.request.put(candidateApi + '/archive', {
          headers: grants,
          data: { isArchived: false, expectedVersion: archived.version },
        }),
      );
      await recruiterPage.reload();
      await expect(recruiterPage.getByText(/^Awaiting Personnel\./)).toBeVisible();
    } else {
      await expect(
        recruiterPage.getByRole('button', { name: 'Record employment', exact: true }),
      ).toBeVisible();
      await closeView(recruiterPage);
    }
    const personnelPage = await openView(personnel, '05-personnel-handoff');
    if (verifyScopedRecovery) {
      const intakeList = (url: URL) => url.origin + url.pathname === intake;
      await personnelPage.route(intakeList, async (route) => {
        const response = await route.fetch();
        const batch = (await response.json()) as Schema['PagedResultOfHireEmploymentIntakeItem'];
        await route.fulfill({
          response,
          json: {
            ...batch,
            totalCount: Number(batch.pageIndex) === 0 ? Number(batch.pageSize) + 1 : 1,
          },
        });
      });
      await personnelPage.goto(personnelOrigin + root + '/people');
      await click(personnelPage.getByRole('button', { name: 'Open navigation', exact: true }));
      await click(personnelPage.getByRole('link', { name: 'Confirmed hires', exact: true }));
      await click(personnelPage.getByRole('button', { name: 'Next', exact: true }));
      await expect(
        personnelPage.getByText('There are no confirmed hires on this page.'),
      ).toBeVisible();
      await personnelPage.unroute(intakeList);
      await click(personnelPage.getByRole('button', { name: 'Back to first page', exact: true }));
      await click(personnelPage.getByRole('link', { name: candidateName, exact: true }));
    } else {
      await personnelPage.goto(candidateUrl);
    }
    const handoff = verifyScopedRecovery
      ? personnelPage.getByRole('dialog', { name: 'Personnel handoff', exact: true })
      : personnelPage;
    await expect(handoff.getByText('Personnel handoff', { exact: true })).toBeVisible();
    await expect(
      handoff.getByText(new RegExp(`Agreed employment start.*${joiningOn}`)),
    ).toBeVisible();
    if (personnel !== recruiter) {
      await expect(
        personnelPage.getByText('Built internal APIs and supported production rollback.', {
          exact: true,
        }),
      ).toHaveCount(0);
    }
    if (personSlug) {
      await click(personnelPage.getByRole('combobox', { name: 'Personnel record', exact: true }));
      await click(personnelPage.getByRole('option', { name: candidateName, exact: true }));
    }
    await click(handoff.getByRole('button', { name: 'Record employment', exact: true }));
    const link = handoff.getByRole('link', { name: 'Prepare probation', exact: true });
    await expect(link).toBeVisible();
    const probation = new URL((await link.getAttribute('href'))!, personnelOrigin);
    if (personSlug) expect(probation.searchParams.get('person')).toBe(personSlug);
    if (onOnboardingHandoff) {
      const onboarding = handoff.getByRole('link', {
        name: 'Prepare onboarding',
        exact: true,
      });
      await expect(onboarding).toBeVisible();
      await onOnboardingHandoff(personnelPage, onboarding);
    }
    if (verifyScopedRecovery) {
      await recruiterPage.reload();
      await expect(recruiterPage.getByText(/^Employment recorded in Personnel\./)).toBeVisible();
    }
    return probation.toString();
  } finally {
    await restoreRecruiterPermissions?.();
    await Promise.all(Array.from(recordings.keys(), closeView));
  }
}
