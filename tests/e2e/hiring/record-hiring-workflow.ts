import type { components } from '../../../packages/api-client/src/generated/api';
import { hiringOrigin, personnelOrigin } from '../environment';
import {
  expect,
  test,
  type APIResponse,
  type BrowserContext,
  type Locator,
  type Page,
} from '../fixtures';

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
  onOnboardingHandoff,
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
  onOnboardingHandoff?: (page: Page, link: Locator) => Promise<void>;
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
      async function saveAssignments() {
        await click(
          recruiterPage.getByRole('button', { name: 'Assign stage participants', exact: true }),
        );
        await click(assignment.getByRole('combobox', { name: approvalRole, exact: true }));
        await click(recruiterPage.getByRole('option', { name: 'Browser Outsider', exact: true }));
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
        await expect(
          pmPage.getByRole('link', { name: 'Return to candidate workflow', exact: true }),
        ).toBeVisible();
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
        const collected = await data<{ items: unknown[] }>(
          await approver.request.get(sessionApi + '/report/published'),
        );
        expect(collected.items).toHaveLength(2);
        await closeView(pmPage);
      }

      await approverPage.goto(candidateUrl);
      await expect(approverPage.getByText(summary)).toBeVisible();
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
    await action(recruiterPage, 'Confirm hire', (dialog) =>
      dialog.getByLabel('Agreed employment start', { exact: true }).fill(joiningOn),
    );
    await closeView(recruiterPage);
    const personnelPage = await openView(personnel, '05-personnel-handoff');
    await personnelPage.goto(candidateUrl);
    await expect(personnelPage.getByText('Personnel handoff', { exact: true })).toBeVisible();
    await expect(
      personnelPage.getByText(new RegExp(`Agreed employment start.*${joiningOn}`)),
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
    await click(personnelPage.getByRole('button', { name: 'Record employment', exact: true }));
    const link = personnelPage.getByRole('link', { name: 'Prepare probation', exact: true });
    await expect(link).toBeVisible();
    const probation = new URL((await link.getAttribute('href'))!, personnelOrigin);
    if (personSlug) expect(probation.searchParams.get('person')).toBe(personSlug);
    if (onOnboardingHandoff) {
      const onboarding = personnelPage.getByRole('link', {
        name: 'Prepare onboarding',
        exact: true,
      });
      await expect(onboarding).toBeVisible();
      await onOnboardingHandoff(personnelPage, onboarding);
    }
    return probation.toString();
  } finally {
    await Promise.all(Array.from(recordings.keys(), closeView));
  }
}
