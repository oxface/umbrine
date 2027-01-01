import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, Fragment, useLayoutEffect, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

// Each form that saves with its own button, mounted for real between stand-ins for its transport,
// its neighbours and the shared controls. The warning is the real registration in the provider.

class ApiError extends Error {
  readonly status = 409;
}
type Modules = Record<string, unknown>;
type Component = (props: Record<string, unknown>) => ReactNode;
type Field = HTMLInputElement & { edit: (value: string) => void };
type FieldProps = {
  label: string;
  value: string;
  disabled?: boolean;
  onChange: (value: string) => void;
};
type Screen = Awaited<ReturnType<typeof screen>>;
type Form = {
  name: string;
  path: string;
  modules: (request: (...args: unknown[]) => Promise<unknown>) => Modules;
  view: (exports: Modules) => Component;
  props?: Record<string, unknown>;
  cache?: [query.QueryKey, unknown][];
  /** The record that its page reads from the query cache and passes in, so a save updates it. */
  record?: { prop: string; key: query.QueryKey; initial: unknown };
  /** Enters an edit, or opens the confirmation of an action without fields. */
  prepare: (view: Screen) => Promise<void>;
  save: string;
  result: unknown;
  /** Closing and approving have no fields, so a refusal leaves nothing unsaved. */
  hasFields?: false;
};

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: Error) => void;
  const promise = new Promise<T>((done, fail) => {
    resolve = done;
    reject = fail;
  });
  return { promise, resolve, reject };
}

const passthrough = ({ children }: { children?: ReactNode }) =>
  createElement(Fragment, null, children);
const nothing = () => null;
const button = ({
  children,
  disabled,
  onClick,
  type = 'button',
}: {
  children?: ReactNode;
  disabled?: boolean;
  onClick?: () => void;
  type?: 'button' | 'submit';
}) => createElement('button', { disabled, onClick, type }, children);
const input = ({ label, value, disabled, onChange }: FieldProps) =>
  createElement('input', {
    'data-field': label,
    value,
    disabled,
    onChange: () => {},
    ref: (element: HTMLInputElement | null) => {
      if (element) (element as Field).edit = onChange;
    },
  });
const choice = (label: string, onChoose: () => void) =>
  createElement('button', { type: 'button', onClick: onChoose }, label);

const components: Modules = {
  button: { Button: button, buttonVariants: () => '' },
  'field-select': { FieldSelect: input },
  'text-field': { TextField: input },
  'form-text-field': {
    FormTextField: ({
      field,
      ...props
    }: Omit<FieldProps, 'value' | 'onChange'> & {
      field: { state: { value: string }; handleChange: (value: string) => void };
    }) => input({ ...props, value: field.state.value, onChange: field.handleChange }),
  },
  'error-message': {
    ErrorMessage: ({ error }: { error?: Error | null }) =>
      error ? createElement('p', { role: 'alert' }, error.message) : null,
  },
  'query-content': {
    QueryContent: ({
      state,
      children,
    }: {
      state: { data?: unknown };
      children: (data: unknown) => ReactNode;
    }) => (state.data === undefined ? null : children(state.data)),
  },
  'record-tabs': {
    RecordTabs: ({ items }: { items: { value: string; content: ReactNode }[] }) =>
      items.map((item) => createElement(Fragment, { key: item.value }, item.content)),
  },
  'collection-results': {
    CollectionResults: ({
      table,
      onOpenRecord,
    }: {
      table: { data: { id: string }[] };
      onOpenRecord?: (row: unknown) => void;
    }) =>
      table.data.map((row) =>
        createElement(
          Fragment,
          { key: row.id },
          choice(`open ${row.id}`, () => onOpenRecord?.(row)),
        ),
      ),
  },
  'alert-dialog': new Proxy(
    {
      AlertDialog: ({ open, children }: { open: boolean; children?: ReactNode }) =>
        open ? children : null,
      AlertDialogAction: button,
      AlertDialogCancel: button,
    },
    { get: (known, key) => Reflect.get(known, key) ?? passthrough },
  ),
};

async function screen(t: TestContext, form: Form) {
  const window = new Window({ url: 'https://forms.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    IS_REACT_ACT_ENVIRONMENT: true,
  })) {
    originals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }
  query.notifyManager.setScheduler(queueMicrotask);
  const client = new query.QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity, staleTime: Infinity } },
  });
  for (const [key, data] of form.cache ?? []) client.setQueryData(key, data);
  if (form.record) client.setQueryData(form.record.key, form.record.initial);

  const answer = deferred<unknown>();
  const refreshed = deferred<void>();
  const refreshes = t.mock.method(client, 'invalidateQueries', () => refreshed.promise);
  const request = t.mock.fn((..._args: unknown[]) => answer.promise);

  const packages: Modules = {
    '@tanstack/react-query': query,
    '@tanstack/react-router': { Link: passthrough },
    '@tanstack/react-table': { useTable: ({ data }: { data: unknown[] }) => ({ data }) },
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'editor' } }) },
    '@umbrine/api-client': { ApiError },
    '@umbrine/i18n': {
      useLocale: () => 'en',
      formatDateTime: String,
      useTranslation: () => ({
        t: (select: (keys: object) => string) => select(new Proxy({}, { get: (_, key) => key })),
      }),
    },
    '@umbrine/time-reporting-work': {
      absenceCategoryLabels: {},
      formatReportingMonth: String,
      formatWorkDate: String,
      timeReportingQueryKey: () => ['time-reporting'],
    },
    '@umbrine/ui/lib/collection-table': { collectionTableFeatures: {} },
  };
  const loaded = new Map<string, Modules>();
  function load(path: string, neighbours: Modules): Modules {
    const known = loaded.get(path);
    if (known) return known;

    const source = new URL(`../../${path}`, import.meta.url);
    const require = createRequire(source);
    const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
      compilerOptions: {
        module: ts.ModuleKind.CommonJS,
        target: ts.ScriptTarget.ES2022,
        jsx: ts.JsxEmit.ReactJSX,
      },
    }).outputText;
    const exports: Modules = {};
    loaded.set(path, exports);
    compileFunction(compiled, ['require', 'exports'])((id: string): unknown => {
      if (id in neighbours) return neighbours[id];
      if (id in packages) return packages[id];
      if (id === '@umbrine/ui/components/unsaved-changes')
        return load('packages/ui/src/components/unsaved-changes.tsx', {
          './unsaved-changes-dialog': { UnsavedChangesDialog: nothing },
        });

      const [, kind, name] = /^@umbrine\/ui\/(components|hooks)\/(.+)$/.exec(id) ?? [];
      if (kind === 'hooks') return load(`packages/ui/src/hooks/${name}.ts`, {});
      if (kind === 'components')
        return components[name!] ?? new Proxy({}, { get: () => passthrough });
      return require(id);
    }, exports);
    return exports;
  }

  const View = form.view(load(form.path, form.modules(request)));
  const { UnsavedChangesProvider, useHasUnsavedChanges } = load(
    'packages/ui/src/components/unsaved-changes.tsx',
    {},
  ) as { UnsavedChangesProvider: typeof passthrough; useHasUnsavedChanges: () => boolean };
  function Page() {
    const { data } = query.useQuery({
      queryKey: form.record?.key ?? ['none'],
      queryFn: query.skipToken,
    });
    const record = form.record && { [form.record.prop]: data };
    return createElement(View, { organizationSlug: 'org', ...form.props, ...record });
  }
  let warns = false;
  function Warning() {
    const blocked = useHasUnsavedChanges();
    useLayoutEffect(() => {
      warns = blocked;
    }, [blocked]);
    return null;
  }

  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    refreshed.resolve();
    answer.resolve(form.result);
    await flush(() => root.unmount());
    client.clear();
    query.notifyManager.setScheduler((callback) => setTimeout(callback, 0));
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  await flush(() =>
    root.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(UnsavedChangesProvider, null, createElement(Warning), createElement(Page)),
      ),
    ),
  );

  const buttons = (label: string) =>
    Array.from(container.querySelectorAll('button')).filter(
      (element) => element.textContent === label,
    );
  return {
    answer,
    refreshed,
    refreshes,
    request,
    flush,
    get warns() {
      return warns;
    },
    get error() {
      return container.querySelector('[role=alert]')?.textContent;
    },
    isEnabled: (label: string) => buttons(label).some((element) => !element.disabled),
    /** Presses the last enabled button with this label: a confirmation follows its trigger. */
    press: (label: string) =>
      flush(() => {
        const target = buttons(label)
          .filter((element) => !element.disabled)
          .at(-1);
        assert.ok(target, `Expected an enabled button ${label}`);
        target.click();
      }),
    edit: (label: string, value: string) =>
      flush(() => {
        const field = container.querySelector(`[data-field="${label}"]`) as unknown as Field | null;
        assert.ok(field && !field.disabled, `Expected an enabled field ${label}`);
        field.edit(value);
      }),
  };
}

/** Shows a hook that owns a form as one field and its save button. */
const hookView =
  (
    useEditor: (props: Record<string, unknown>) => {
      value: string;
      pending: boolean;
      change: (value: string) => void;
      save: () => void;
    },
  ): Component =>
  (props) => {
    const editor = useEditor(props);
    return createElement(
      Fragment,
      null,
      input({
        label: 'field',
        value: editor.value,
        disabled: editor.pending,
        onChange: editor.change,
      }),
      button({ children: 'save', disabled: editor.pending, onClick: editor.save }),
    );
  };
const component =
  (name: string) =>
  (exports: Modules): Component =>
    exports[name] as Component;
// The hooks are typed in their applications; only the members used here matter.
type AnyHook = (...args: unknown[]) => any;

const hiring = 'apps/hiring/src/features';
const growth = 'apps/growth/src/features';
const preparation = {
  version: 1,
  openingVersion: 1,
  sourceVersion: 'source',
  currentFingerprint: 'basis',
  canReview: true,
  coordinator: null,
  reviewer: null,
};
const interviewPreparation = {
  activityKey: 0,
  considerationSlug: 'case',
  version: 1,
  sourceVersion: 'source',
  isSourceChanged: false,
  sections: [{ section: { key: 'intro' }, selection: { deliveryNotes: '' } }],
};
const expertise = {
  personSlug: 'ada',
  version: 1,
  criteria: [],
  isAcceptingInterviews: true,
  technologies: [],
  notes: '',
};
const assessors = (...ids: string[]) => ({
  state: 'active',
  version: ids.length,
  assessors: ids.map((userId) => ({ actor: { userId, displayName: userId } })),
});
const participants = (...ids: string[]) => ({
  displayName: 'Ada',
  version: ids.length,
  participants: ids.map((userId) => ({
    userId,
    kind: 'mentor',
    displayName: userId,
    isAvailable: true,
  })),
});
const noCandidates = {
  candidates: async () => ({ items: [], pageIndex: 0, pageSize: 25, totalCount: 0 }),
};
const hire = { version: 1, candidateName: 'Morgan', startOn: '2027-01-04', personSlug: null };
const proposal = {
  id: 'proposal',
  status: 'Pending',
  personName: 'Ada',
  changes: [],
  originalMonth: '2026-12',
  reportingMonth: '2027-01',
  sourceVersion: 1,
};

const assessorForm: Form = {
  name: 'AssessorEditor',
  path: `${growth}/mentoring/AssessorEditor.tsx`,
  modules: (request) => ({
    './assessors-api': { assessorsApi: { change: request } },
    './api': { mentoringApi: noCandidates },
    './AssessorList': {
      AssessorList: ({ onRemove }: { onRemove: (assessor: unknown) => void }) =>
        choice('remove grace', () => onRemove(assessors('grace').assessors[0])),
    },
    './AssignmentHistory': { AssignmentHistory: nothing },
  }),
  view: component('AssessorEditor'),
  props: { personSlug: 'ada', userId: 'editor', roadmapId: 'roadmap' },
  cache: [[['growth-assessors', 'editor', 'org', 'ada', 'roadmap'], assessors('grace')]],
  prepare: (view) => view.edit('chooseAssessor', 'linus'),
  save: 'assign',
  result: assessors('grace', 'linus'),
};
const participantForm: Form = {
  name: 'ParticipantEditor',
  path: `${growth}/mentoring/ParticipantEditor.tsx`,
  modules: (request) => ({
    './api': { mentoringApi: { ...noCandidates, change: request } },
    './ParticipantList': {
      ParticipantList: ({ onRemove }: { onRemove: (participant: unknown) => void }) =>
        choice('remove grace', () => onRemove(participants('grace').participants[0])),
    },
    './AssignmentHistory': { AssignmentHistory: nothing },
    './RoadmapAssessors': { RoadmapAssessors: nothing },
  }),
  view: component('ParticipantEditor'),
  props: { personSlug: 'ada', userId: 'editor', onClose: () => {} },
  cache: [[['growth-participants', 'editor', 'org', 'ada'], participants('grace')]],
  prepare: (view) => view.edit('choosePerson', 'linus'),
  save: 'add',
  result: participants('grace', 'linus'),
};

const forms: Form[] = [
  {
    name: 'OpeningTeamForm',
    path: `${hiring}/openings/preparation/OpeningTeamForm.tsx`,
    modules: (request) => ({
      './api': { preparationApi: { saveTeam: request } },
      './OpeningTeamPersonPicker': {
        OpeningTeamPersonPicker: ({
          value,
          onChange,
          ...props
        }: Omit<FieldProps, 'value' | 'onChange'> & {
          value: { personId: string } | null;
          onChange: (person: { personId: string }) => void;
        }) =>
          input({
            ...props,
            value: value?.personId ?? '',
            onChange: (personId) => onChange({ personId }),
          }),
      },
    }),
    view: component('OpeningTeamForm'),
    props: { openingSlug: 'opening' },
    record: {
      prop: 'initial',
      key: ['opening-preparation', 'editor', 'org', 'opening'],
      initial: preparation,
    },
    prepare: (view) => view.edit('preparation.coordinator', 'ada'),
    save: 'preparation.saveTeam',
    result: { ...preparation, version: 2, coordinator: { personId: 'ada' } },
  },
  {
    name: 'OpeningPreparationReviewForm',
    path: `${hiring}/openings/preparation/OpeningPreparationReviewForm.tsx`,
    modules: (request) => ({ './api': { preparationApi: { recordReview: request } } }),
    view: component('OpeningPreparationReviewForm'),
    props: { openingSlug: 'opening', authoringPending: false },
    record: {
      prop: 'preparation',
      key: ['opening-preparation', 'editor', 'org', 'opening'],
      initial: preparation,
    },
    prepare: (view) => view.edit('preparation.comment', 'Ready'),
    save: 'preparation.recordReview',
    result: { ...preparation, version: 2 },
  },
  {
    name: 'useInterviewPreparationEditor',
    path: `${hiring}/considerations/preparation/useInterviewPreparationEditor.ts`,
    modules: (request) => ({ './api': { preparationApi: { save: request } } }),
    view: (exports) => {
      const useEditor = exports.useInterviewPreparationEditor as AnyHook;
      return hookView(({ initial }) => {
        const editor = useEditor('org', initial, true);
        const [section] = editor.sections;
        return {
          value: section.selection.deliveryNotes,
          pending: editor.pending,
          change: (deliveryNotes) =>
            editor.update(0, { ...section, selection: { ...section.selection, deliveryNotes } }),
          save: () => editor.save.mutate(),
        };
      });
    },
    record: {
      prop: 'initial',
      key: ['interview-preparation', 'editor', 'org', 'case', 0],
      initial: interviewPreparation,
    },
    prepare: (view) => view.edit('field', 'Start with the recovery case'),
    save: 'save',
    result: {
      ...interviewPreparation,
      version: 2,
      sections: [
        {
          section: { key: 'intro' },
          selection: { deliveryNotes: 'Start with the recovery case' },
        },
      ],
    },
  },
  {
    name: 'useInterviewerExpertiseEditor',
    path: `${hiring}/interviewers/useInterviewerExpertiseEditor.ts`,
    modules: (request) => ({ './api': { interviewersApi: { saveExpertise: request } } }),
    view: (exports) => {
      const useEditor = exports.useInterviewerExpertiseEditor as AnyHook;
      const onSaved = () => {};
      return hookView(({ initial }) => {
        const editor = useEditor('org', initial, onSaved);
        return {
          value: editor.values.notes,
          pending: editor.pending,
          change: (notes) => editor.form.setFieldValue('notes', notes),
          save: () => editor.save.mutate(),
        };
      });
    },
    record: {
      prop: 'initial',
      key: ['interviewer-expertise', 'editor', 'org', 'ada'],
      initial: expertise,
    },
    prepare: (view) => view.edit('field', 'Distributed systems'),
    save: 'save',
    result: { ...expertise, version: 2, notes: 'Distributed systems' },
  },
  {
    name: 'useFormatDefaultsEditor',
    path: `${hiring}/interview-assessment-format/useFormatDefaultsEditor.ts`,
    modules: (request) => ({ './api': { assessmentFormatApi: { saveDefaults: request } } }),
    view: (exports) => {
      const useEditor = exports.useFormatDefaultsEditor as AnyHook;
      const options = {
        initial: { version: 1, overallSummary: '', criterionFinding: '' },
        organizationSlug: 'org',
        queryKey: ['defaults'],
      };
      return hookView(() => {
        const editor = useEditor(options);
        return {
          value: editor.form.state.values.overallSummary,
          pending: editor.pending,
          change: (summary) => editor.form.setFieldValue('overallSummary', summary),
          save: editor.submit,
        };
      });
    },
    prepare: (view) => view.edit('field', 'Short summary'),
    save: 'save',
    result: { version: 2, overallSummary: 'Short summary', criterionFinding: '' },
  },
  {
    name: 'ExperiencePolicy',
    path: `${growth}/experience/ExperiencePolicy.tsx`,
    modules: (request) => ({
      './api': {
        experienceApi: { applyPolicy: request },
        experienceKey: (userId: string, slug: string) => ['experience', userId, slug],
      },
    }),
    view: component('ExperiencePolicy'),
    props: { userId: 'editor', editable: true },
    cache: [
      [
        ['experience', 'editor', 'org', 'policy'],
        { revision: 1, activeMonthsPerXp: 6, description: 'Initial' },
      ],
    ],
    prepare: (view) => view.edit('policyDescription', 'Changed'),
    save: 'applyPolicy',
    result: { revision: 2, activeMonthsPerXp: 6, description: 'Changed' },
  },
  {
    name: 'CloseRoadmap',
    path: `${growth}/roadmap/CloseRoadmap.tsx`,
    modules: (request) => ({
      './api': { roadmapApi: { close: request, objectives: async () => ({ totalCount: 0 }) } },
    }),
    view: component('CloseRoadmap'),
    props: { userId: 'editor', roadmap: { id: 'roadmap' }, disabled: false },
    prepare: (view) => view.press('closeRoadmap'),
    save: 'closeRoadmap',
    result: undefined,
    hasFields: false,
  },
  assessorForm,
  participantForm,
  {
    name: 'PersonJobProfiles',
    path: 'apps/personnel/src/features/people/editor/PersonJobProfiles.tsx',
    modules: (request) => ({
      '../usePersonnelPermissions': {
        usePersonnelPermissions: () => ({
          query: { data: ['personnel.people.assign-role-profile'] },
        }),
      },
      './job-profiles-api': {
        jobProfilesApi: { end: request, assign: request, options: noCandidates.candidates },
      },
    }),
    view: component('PersonJobProfiles'),
    props: { personSlug: 'ada' },
    cache: [[['person-job-profiles', 'editor', 'org', 'ada'], { version: 1, assignments: [] }]],
    prepare: async (view) => {
      await view.press('roles.assign');
      await view.edit('roles.profile', 'engineer');
      await view.edit('roles.startsOn', '2027-01-04');
      await view.edit('roles.reason', 'New role');
    },
    save: 'roles.save',
    result: undefined,
  },
  {
    name: 'ConfirmedHirePanel',
    path: 'apps/personnel/src/features/hire-intake/ConfirmedHirePanel.tsx',
    modules: (request) => ({
      '../people/api': { api: {}, ApiError },
      './api': { confirmedHiresApi: { record: request } },
    }),
    view: component('ConfirmedHirePanel'),
    props: { considerationSlug: 'case', onClose: () => {} },
    cache: [
      [['confirmed-hire', 'editor', 'org', 'case'], hire],
      [['people', 'editor', 'org'], []],
    ],
    prepare: (view) => view.edit('confirmedHires.person', 'ada'),
    save: 'confirmedHires.recordEmployment',
    result: { ...hire, version: 2, personSlug: 'ada', employmentPeriodId: 'period' },
  },
  {
    name: 'ProjectOvertimeApprover',
    path: 'apps/projects/src/features/projects/ProjectOvertimeApprover.tsx',
    modules: (request) => ({
      './api': { projectsApi: { configureOvertimeApprover: request } },
      './useProjectReviewer': { useProjectReviewerCandidates: () => ({ data: [] }) },
    }),
    view: component('ProjectOvertimeApprover'),
    props: { projectId: 'project' },
    cache: [[['project-overtime-approver', 'editor', 'org', 'project'], { personId: null }]],
    prepare: async (view) => {
      await view.press('changeOvertimeApprover');
      await view.edit('overtimeApprover', 'ada');
    },
    save: 'saveOvertimeApprover',
    result: { personId: 'ada' },
  },
  {
    name: 'AbsenceReconciliationPanel',
    path: 'apps/organization/src/features/organizations/time-reporting/AbsenceReconciliationPanel.tsx',
    modules: (request) => ({
      './api': {
        absenceReconciliationApi: { approve: request },
        reportingCoverageKey: () => ['coverage'],
      },
    }),
    view: component('AbsenceReconciliationPanel'),
    props: { canApprove: true },
    cache: [
      [
        ['absence-reconciliation', 'editor', 'org', undefined, { index: 0, size: 25 }],
        { items: [proposal], pageIndex: 0, totalCount: 1 },
      ],
    ],
    prepare: (view) => view.press('open proposal'),
    save: 'absenceAdjustmentApprove',
    result: undefined,
    hasFields: false,
  },
];

for (const form of forms) {
  void test(`${form.name}: an accepted save stops the warning while its refreshes run`, async (t) => {
    const view = await screen(t, form);
    assert.equal(view.warns, false);
    await form.prepare(view);
    assert.equal(view.warns, form.hasFields !== false);

    await view.press(form.save);
    assert.equal(view.request.mock.callCount(), 1);
    assert.equal(view.refreshes.mock.callCount(), 0);
    assert.equal(view.warns, true);

    await view.flush(() => view.answer.resolve(form.result));
    assert.ok(view.refreshes.mock.callCount() > 0);
    assert.equal(view.warns, false);
    assert.equal(view.isEnabled(form.save), false);

    await view.flush(() => view.refreshed.resolve());
    assert.equal(view.warns, false);
  });

  void test(`${form.name}: a refused save keeps the warning for its edit`, async (t) => {
    const view = await screen(t, form);
    await form.prepare(view);
    await view.press(form.save);
    await view.flush(() => {
      view.refreshed.resolve();
      view.answer.reject(new ApiError('Refused'));
    });
    assert.equal(view.error ?? 'Refused', 'Refused');
    assert.equal(view.warns, form.hasFields !== false);
  });
}

for (const form of [assessorForm, participantForm]) {
  void test(`${form.name}: a removal keeps the warning for a person who is chosen but not added`, async (t) => {
    const view = await screen(t, { ...form, result: { ...(form.result as object), version: 2 } });
    await form.prepare(view);
    await view.press('remove grace');
    await view.press('remove');
    assert.equal(view.request.mock.callCount(), 1);

    await view.flush(() => view.answer.resolve(form.result));
    assert.ok(view.refreshes.mock.callCount() > 0);
    assert.equal(view.warns, true);

    await view.flush(() => view.refreshed.resolve());
    assert.equal(view.warns, true);
  });
}
