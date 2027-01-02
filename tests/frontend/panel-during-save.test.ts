import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { createElement, type ComponentType } from 'react';
import { portalScreen, typeInto, type Modules } from './portal-screen.ts';

// A panel closes when its save succeeds, so anything entered after pressing the button would be
// lost. These panels are mounted with their real fields, and only their transport is replaced.

type Screen = Awaited<ReturnType<typeof panelScreen>>;
type Panel = {
  name: string;
  path: string;
  component: string;
  props: Record<string, unknown>;
  stubs: (request: (...args: unknown[]) => Promise<unknown>) => Modules;
  /** Shows every kind of field that the panel has, and enters what its save requires. */
  prepare: (view: Screen) => Promise<void>;
  save: string;
  /** What a person can still use during the save, because it changes nothing that is saved. */
  usable?: string[];
};

const controls =
  '[role=dialog] :is(input:not([aria-hidden=true]), textarea, button, [role=checkbox])';

async function panelScreen(t: TestContext, panel: Panel) {
  let refuse!: (reason: Error) => void;
  const answer = new Promise<unknown>((_, reject) => {
    refuse = reject;
  });
  const request = t.mock.fn((..._args: unknown[]) => answer);
  const view = await portalScreen(t, panel.stubs(request));
  const Component = view.load(panel.path)[panel.component] as ComponentType<
    Record<string, unknown>
  >;
  await view.render(createElement(Component, { organizationSlug: 'org', ...panel.props }));

  const name = (element: Element) =>
    element.getAttribute('aria-label') ??
    (element.closest('label') ?? (element as HTMLInputElement).labels?.[0])?.textContent ??
    element.textContent;
  const isDisabled = (element: Element) =>
    (element as HTMLInputElement).disabled || element.getAttribute('aria-disabled') === 'true';
  const all = () => Array.from(view.document.querySelectorAll(controls));
  const press = async (label: string) => {
    const target = Array.from(
      view.document.querySelectorAll<HTMLElement>('button, [role=menuitem]'),
    )
      .filter((element) => name(element) === label && !isDisabled(element))
      .at(-1);
    assert.ok(target, `Expected an enabled ${label}`);
    target.click();
    await view.settle();
  };
  return {
    request,
    press,
    check: async (label: string) => {
      const row = Array.from(view.document.querySelectorAll('label')).find(
        (element) => element.textContent === label,
      );
      row?.querySelector('input')?.click();
      await view.settle();
      assert.equal(row?.querySelector('[role=checkbox]')?.getAttribute('aria-checked'), 'true');
    },
    type: async (label: string, value: string) => {
      typeInto(view.field(label), value);
      await view.settle();
    },
    /** Opens the options with the keyboard, narrows them to this one and takes it. */
    choose: async (label: string, option: string) => {
      const field = view.field(label);
      const key = async (name: string) => {
        field.dispatchEvent(new window.KeyboardEvent('keydown', { key: name, bubbles: true }));
        await view.settle();
      };
      field.focus();
      await key('ArrowDown');
      typeInto(field, option);
      await view.settle();
      await key('Enter');
    },
    refuse: async () => {
      refuse(new Error('Refused'));
      await view.settle();
    },
    get enabled() {
      return all()
        .filter((element) => !isDisabled(element))
        .map(name);
    },
    get entered() {
      return all().map((element) => [
        name(element),
        element.getAttribute('aria-checked') ?? (element as HTMLInputElement).value,
      ]);
    },
    get error() {
      return view.document.querySelector('[role=dialog] [role=alert]')?.textContent;
    },
  };
}

const hiring = 'apps/hiring/src/features';
const growth = 'apps/growth/src/features/performance-reviews';
const close = () => {};

const section = (key: string, criterionSlugs: string[]) => ({
  key,
  title: key,
  objective: '',
  responsibility: 'Developer',
  minutes: 25,
  criterionSlugs,
});
const content = {
  name: 'Technical',
  description: '',
  totalMinutes: 50,
  sections: [section('Coding', ['go', 'removed']), section('Design', ['go', 'sql'])],
};
const interview = {
  name: 'Technical',
  requiresLibraryQuestion: false,
  requiredAssessorCount: 1,
  blueprint: content,
  kitQuestions: [{ sectionKey: 'Coding', slug: 'queues', revision: 1, name: 'Queues' }],
};
const stages = [
  { name: 'Review', kind: 'ApplicationReview', approverRoles: [], interviews: [] },
  ...['Screening', 'Technical'].map((name) => ({
    name,
    kind: 'Assessment',
    approverRoles: ['Approver'],
    interviews: [interview, interview],
  })),
  { name: 'Offer', kind: 'Offer', approverRoles: [], interviews: [] },
];
const criterion = (criterionSlug: string) => ({
  criterionSlug,
  revision: 1,
  content: { name: criterionSlug },
});
const blueprintStub = {
  [`${hiring}/openings/blueprint/api`]: {
    blueprintApi: {
      get: async () => ({
        version: 1,
        content,
        opening: {
          sourceVersion: 'source',
          source: { criteria: [criterion('go'), criterion('sql')] },
          draft: { requirements: [] },
        },
      }),
    },
  },
};
const pipeline = {
  considerationSlug: 'case',
  version: 1,
  evidenceVersion: 1,
  stagePosition: 1,
  template: { stages },
  assignedApprovers: ['ada'],
  assessments: [{ interviewPosition: 0, sessionSlug: 'session', assessorIds: ['ada'] }],
};

const pipelineAction = (action: string, prepare: (view: Screen) => Promise<void>): Panel => ({
  name: `PipelineActionPanel ${action}`,
  path: `${hiring}/workflows/PipelineActionPanel`,
  component: 'PipelineActionPanel',
  props: { pipeline, action, onClose: close, onSaved: close },
  stubs: (request) => ({ [`${hiring}/workflows/api`]: { workflowsApi: { record: request } } }),
  prepare: async (view) => {
    await prepare(view);
    await view.type('workflow.reason', 'Agreed with the team');
  },
  save: `workflow.action.${action}`,
});
const reviewAction = (action: string, prepare: (view: Screen) => Promise<void>): Panel => ({
  name: `ReviewActions ${action}`,
  path: `${growth}/ReviewActions`,
  component: 'ReviewActions',
  props: {
    userId: 'editor',
    review: {
      id: 'review',
      version: 1,
      consolidation: { version: 1 },
      canApprove: true,
      canReturn: true,
      canCancel: true,
      canCoordinate: false,
      stages: [{ key: 'self', name: 'Self review' }],
      participants: [
        { id: 'participant', isActive: true, stageKey: 'self', person: { name: 'Ada' } },
      ],
      skills: [{ skillSlug: 'go', name: 'Go' }],
    },
  },
  stubs: (request) => ({
    [`${growth}/api`]: {
      performanceApi: { cancel: request, decide: request, returnWork: request },
    },
    // Coordination has its own panel and is not part of these actions.
    [`${growth}/ReviewCoordination`]: { ReviewCoordination: () => null },
  }),
  prepare: async (view) => {
    await view.press('controls');
    await view.press(action);
    await prepare(view);
    await view.type('returnReason', 'The evidence is incomplete');
  },
  save: action,
});

const panels: Panel[] = [
  pipelineAction('Advance', (view) =>
    view.type('workflow.handoffNotes', 'Ask about the migration'),
  ),
  pipelineAction('SendOffer', (view) => view.type('workflow.externalReference', 'OFFER-7')),
  pipelineAction('ConfirmHire', (view) => view.type('workflow.startDate', '2027-02-01')),
  {
    name: 'PipelineAssignments',
    path: `${hiring}/workflows/PipelineAssignments`,
    component: 'PipelineAssignments',
    props: { pipeline, onClose: close, onSaved: close },
    stubs: (request) => ({
      [`${hiring}/workflows/api`]: {
        workflowsApi: {
          assign: request,
          members: async () => [
            { id: 'ada', name: 'Ada', canApprove: true },
            { id: 'linus', name: 'Linus', canApprove: true },
          ],
        },
      },
      [`${hiring}/interviews/api`]: {
        interviewsApi: {
          list: async () => ({
            items: [
              { slug: 'session', name: 'Session', activityKey: 11, startedAt: '2027-01-04T09:00Z' },
            ],
          }),
        },
      },
    }),
    prepare: async (view) => {
      await view.check('Linus');
      await view.type('workflow.reason', 'Two assessors');
    },
    save: 'workflow.saveAssignments',
  },
  {
    name: 'WorkflowTemplateEditor',
    path: `${hiring}/workflows/WorkflowTemplateEditor`,
    component: 'WorkflowTemplateEditor',
    props: {
      openingSlug: 'opening',
      initial: { id: 'template', revision: 1, name: 'Engineering', stages },
      onClose: close,
      onPublished: close,
      canPublishAndUse: true,
    },
    stubs: (request) => ({
      ...blueprintStub,
      [`${hiring}/workflows/api`]: { workflowsApi: { publish: request } },
    }),
    prepare: async (view) => {
      await view.type('workflow.templateName', 'Platform hiring');
      await view.press('Coding');
    },
    save: 'workflow.publishTemplate',
    // The four interviews list their two sections, each in a table and as a card, to open them. The
    // last one is the close button of the opened section.
    usable: [...Array.from({ length: 8 }, () => ['Coding', 'Design']).flat(), 'sheet.close'],
  },
  {
    name: 'WorkflowBlueprintEditor',
    path: `${hiring}/workflows/WorkflowBlueprintEditor`,
    component: 'WorkflowBlueprintEditor',
    props: {
      openingSlug: 'opening',
      plan: { version: 1, template: { stages } },
      position: { stage: 1, interview: 0 },
      onClose: close,
      onSaved: close,
    },
    stubs: (request) => ({
      ...blueprintStub,
      [`${hiring}/workflows/api`]: { workflowsApi: { saveBlueprint: request } },
      'apps/hiring/src/shared/access/useHiringPermissions': {
        useHiringPermissions: () => ({ canViewContent: true }),
      },
      [`${hiring}/interview-content/api`]: { api: { list: async () => ({ items: [] }) } },
    }),
    prepare: async (view) => {
      await view.type('blueprint.name', 'Technical and design');
      await view.choose('workflow.kitSection', 'Design');
      await view.press('Coding');
    },
    save: 'workflow.saveBlueprint',
    // The sections as above, the opened section's close button and the panel's own.
    usable: ['Coding', 'Design', 'Coding', 'Design', 'sheet.close', 'sheet.close'],
  },
  reviewAction('returnWork', async (view) => {
    await view.choose('participants', 'Ada · Self review');
    await view.check('Go');
  }),
  reviewAction('returnResult', async () => {}),
  reviewAction('cancel', async () => {}),
];

for (const panel of panels) {
  void test(`${panel.name}: its fields are disabled during the save and usable after a refusal`, async (t) => {
    const view = await panelScreen(t, panel);
    await panel.prepare(view);
    const enabled = view.enabled;
    const entered = view.entered;

    await view.press(panel.save);
    assert.equal(view.request.mock.callCount(), 1);
    assert.deepEqual(view.enabled, panel.usable ?? []);

    await view.refuse();
    assert.equal(view.error, 'problem');
    assert.deepEqual(view.entered, entered);
    assert.deepEqual(view.enabled, enabled);
  });
}
