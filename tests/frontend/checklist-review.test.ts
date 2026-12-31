import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, Fragment, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

class ApiError extends Error {
  readonly status = 409;
}
type View = (props: Record<string, unknown>) => ReactNode;
type Field = HTMLElement & { edit: (value: string) => void; disabled: boolean };
type Activity = {
  id: string;
  title: string;
  kind: 'External';
  assigneeId: string | null;
  dueOn: string;
  completedAt: string | null;
  proposedDueOn: string | null;
};
type Case = {
  id: string;
  version: number;
  state: 'Active';
  anchorOn: string;
  presetName: string;
  activities: Activity[];
  history: [];
  accessCutoffToReview: null;
};
type Body = { expectedVersion: number } & Record<string, unknown>;

const members = [
  { userId: 'reviewed-owner', name: 'Reviewed Owner' },
  { userId: 'peer-choice', name: 'Peer Choice' },
  { userId: 'my-choice', name: 'My Choice' },
];

function checklist(version: number, changes: Partial<Case> = {}, activity: Partial<Activity> = {}) {
  return {
    id: 'case',
    version,
    state: 'Active',
    anchorOn: '2027-02-01',
    presetName: 'Offboarding',
    history: [],
    accessCutoffToReview: null,
    activities: [
      {
        id: 'laptop',
        title: 'Return laptop',
        kind: 'External',
        assigneeId: 'reviewed-owner',
        dueOn: '2027-01-25',
        completedAt: null,
        proposedDueOn: null,
        ...activity,
      },
    ],
    ...changes,
  } satisfies Case;
}

function screen(t: TestContext) {
  const window = new Window({ url: 'https://personnel.example.test' });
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
  const client = new query.QueryClient();
  const remote = { version: 1 };
  const calls: { action: string; body: Body }[] = [];
  const respond = (action: string) => async (body: Body) => {
    calls.push({ action, body });
    if (body.expectedVersion !== remote.version) throw new ApiError('record.conflict');
    remote.version += 1;
    return { case: checklist(remote.version) };
  };
  const api = {
    reassignActivity: respond('reassign'),
    changeDate: respond('changeDate'),
    adjustDeadline: respond('adjustDeadline'),
    applyDeadlines: respond('applyDeadlines'),
  };
  const children = ({ children }: { children?: ReactNode }) => createElement('div', null, children);
  const field = ({
    label,
    value,
    onChange,
    disabled,
  }: {
    label: string;
    value: string;
    onChange: (value: string) => void;
    disabled?: boolean;
  }) =>
    createElement('input', {
      'data-field': label,
      value,
      disabled,
      onChange: () => {},
      ref: (element: HTMLInputElement | null) => {
        if (element) (element as unknown as Field).edit = onChange;
      },
    });
  const adapters: Record<string, unknown> = {
    '@tanstack/react-query': query,
    '@umbrine/api-client': { ApiError },
    '@umbrine/i18n': {
      useLocale: () => 'en-GB',
      useTranslation: () => ({
        t: (select: (keys: object) => string) => select(new Proxy({}, { get: (_, key) => key })),
      }),
    },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: () => {} },
    '@umbrine/ui/components/button': {
      Button: ({ children, ...props }: { children?: ReactNode }) =>
        createElement('button', props, children),
    },
    '@umbrine/ui/components/alert': {
      Alert: ({ children }: { children?: ReactNode }) =>
        createElement('div', { 'data-notice': true }, children),
      AlertTitle: children,
      AlertDescription: children,
    },
    '@umbrine/ui/components/error-message': {
      ErrorMessage: ({ error }: { error?: Error | null }) =>
        error ? createElement('p', { role: 'alert' }, error.message) : null,
    },
    '@umbrine/ui/components/field-select': { FieldSelect: field },
    '@umbrine/ui/components/text-field': { TextField: field },
    '@umbrine/ui/components/record-panel': {
      RecordPanel: ({ children }: { children?: ReactNode }) =>
        createElement('section', null, children),
    },
    '@umbrine/ui/components/table': {
      Table: children,
      TableBody: children,
      TableCell: children,
      TableHead: children,
      TableHeader: children,
      TableRow: children,
    },
    './api': { checklistApi: () => api },
  };
  function moduleAt(path: string) {
    const source = new URL(path, import.meta.url);
    const require = createRequire(source);
    const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
      compilerOptions: {
        module: ts.ModuleKind.CommonJS,
        target: ts.ScriptTarget.ES2022,
        jsx: ts.JsxEmit.ReactJSX,
      },
    }).outputText;
    const exports: Record<string, unknown> = {};
    compileFunction(compiled, ['require', 'exports'])((id: string) => {
      if (id in adapters) return adapters[id];
      if (id.startsWith('./')) return moduleAt(new URL(`${id}.tsx`, source).href);
      return require(id);
    }, exports);
    return exports;
  }
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    await flush(() => root.unmount());
    client.clear();
    query.notifyManager.setScheduler((callback) => setTimeout(callback, 0));
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  const button = (label: string) =>
    Array.from(container.querySelectorAll('button')).find((button) => button.textContent === label);
  return {
    remote,
    calls,
    moduleAt,
    render: (View: View, props: Record<string, unknown>) =>
      flush(() =>
        root.render(
          createElement(
            query.QueryClientProvider,
            { client },
            createElement(Fragment, null, createElement(View, props)),
          ),
        ),
      ),
    edit: (label: string, value: string) =>
      flush(() => {
        const field = container.querySelector(`[data-field="${label}"]`) as unknown as Field;
        assert(field, `Expected field ${label}`);
        field.edit(value);
      }),
    value: (label: string) =>
      (container.querySelector(`[data-field="${label}"]`) as unknown as HTMLInputElement).value,
    buttonDisabled: (label: string) => button(label)?.disabled,
    click: (label: string) =>
      flush(() => {
        const target = button(label);
        assert(target, `Expected button ${label}`);
        target.click();
      }),
    submit: () =>
      flush(() =>
        container
          .querySelector('form')!
          .dispatchEvent(new window.Event('submit', { bubbles: true, cancelable: true })),
      ),
    complete: flush,
    notice: () => container.querySelector('[data-notice]')?.textContent ?? undefined,
  };
}

function checklistControl(t: TestContext, file: string, name: string, process: string) {
  const view = screen(t);
  const View = view.moduleAt(`../../apps/personnel/src/features/checklists/${file}`)[name] as View;
  const saved: unknown[] = [];
  let conflicts = 0;
  const props = (item: Case) => ({
    address: { organizationSlug: 'aster', personSlug: 'leaver', process },
    item,
    members,
    busy: false,
    onSaved: async (workspace: unknown) => {
      saved.push(workspace);
    },
    onConflict: async () => {
      conflicts += 1;
    },
  });
  return {
    ...view,
    saved,
    conflicts: () => conflicts,
    show: (item: Case) => view.render(View, props(item)),
  };
}

function reassignment(t: TestContext) {
  const view = checklistControl(
    t,
    'ChecklistReassignment.tsx',
    'ChecklistReassignment',
    'offboarding',
  );
  return {
    ...view,
    async choose() {
      await view.click('checklistAssignment.reassign');
      await view.edit('onboarding.activity', 'laptop');
      await view.edit('onboarding.assignee', 'my-choice');
    },
  };
}

void test('a retained reassignment is not saved over a newer assignee without re-confirmation', async (t) => {
  const view = reassignment(t);
  await view.show(checklist(1));
  await view.choose();

  view.remote.version = 2;
  await view.show(checklist(2, {}, { assigneeId: 'peer-choice' }));

  assert.equal(view.value('onboarding.assignee'), 'my-choice');
  await view.submit();
  assert.deepEqual(view.calls, []);
  assert.match(view.notice() ?? '', /Peer Choice/);
  assert.match(view.notice() ?? '', /Reviewed Owner/);
  assert.match(view.notice() ?? '', /My Choice/);
  assert.equal(view.buttonDisabled('checklistAssignment.save'), true);

  await view.click('checklistReview.confirm');
  assert.equal(view.notice(), undefined);
  assert.equal(view.value('onboarding.assignee'), 'my-choice');
  await view.submit();
  assert.deepEqual(
    view.calls.map(({ body }) => body),
    [{ activityId: 'laptop', assigneeId: 'my-choice', expectedVersion: 2 }],
  );
  assert.equal(view.saved.length, 1);
});

void test('a stale reassignment refused by the server waits for re-confirmation after the refresh', async (t) => {
  const view = reassignment(t);
  await view.show(checklist(1));
  await view.choose();

  view.remote.version = 2;
  await view.submit();
  assert.deepEqual(
    view.calls.map(({ body }) => body.expectedVersion),
    [1],
  );
  assert.equal(view.conflicts(), 1);

  await view.show(checklist(2, {}, { assigneeId: 'peer-choice' }));
  assert.match(view.notice() ?? '', /Peer Choice/);
  assert.equal(view.buttonDisabled('checklistAssignment.save'), true);
  await view.submit();
  assert.equal(view.calls.length, 1);

  await view.click('checklistReview.confirm');
  await view.submit();
  assert.deepEqual(
    view.calls.map(({ body }) => body.expectedVersion),
    [1, 2],
  );
  assert.equal(view.saved.length, 1);
});

void test('a reassignment on an unchanged checklist saves against the reviewed version', async (t) => {
  const view = reassignment(t);
  await view.show(checklist(1));
  await view.choose();

  assert.equal(view.notice(), undefined);
  await view.submit();
  assert.deepEqual(
    view.calls.map(({ body }) => body),
    [{ activityId: 'laptop', assigneeId: 'my-choice', expectedVersion: 1 }],
  );
  assert.equal(view.saved.length, 1);
});

function dateControls(t: TestContext) {
  return checklistControl(t, 'ChecklistDateControls.tsx', 'ChecklistDateControls', 'onboarding');
}

void test('a retained joining-date draft is not saved over a newer date without re-confirmation', async (t) => {
  const view = dateControls(t);
  await view.show(checklist(1));
  await view.click('checklistDates.joining');
  await view.edit('checklistDates.newDate', '2027-02-10');

  view.remote.version = 2;
  await view.show(checklist(2, { anchorOn: '2027-02-05' }));

  assert.equal(view.value('checklistDates.newDate'), '2027-02-10');
  await view.submit();
  assert.deepEqual(view.calls, []);
  assert.match(view.notice() ?? '', /1 Feb 2027/);
  assert.match(view.notice() ?? '', /5 Feb 2027/);
  assert.match(view.notice() ?? '', /10 Feb 2027/);
  assert.equal(view.buttonDisabled('checklistDates.saveDate'), true);

  await view.click('checklistReview.confirm');
  assert.equal(view.notice(), undefined);
  assert.equal(view.value('checklistDates.newDate'), '2027-02-10');
  await view.submit();
  assert.deepEqual(view.calls, [
    { action: 'changeDate', body: { expectedVersion: 2, date: '2027-02-10' } },
  ]);
  assert.equal(view.saved.length, 1);
});

void test('a stale deadline override refused by the server waits for re-confirmation after the refresh', async (t) => {
  const view = dateControls(t);
  await view.show(checklist(1));
  await view.click('checklistDates.adjust');
  await view.edit('onboarding.activity', 'laptop');
  assert.equal(view.value('onboarding.dueOn'), '2027-01-25');
  await view.edit('onboarding.dueOn', '2027-01-28');

  view.remote.version = 2;
  await view.submit();
  assert.deepEqual(
    view.calls.map(({ body }) => body.expectedVersion),
    [1],
  );
  assert.equal(view.conflicts(), 1);

  await view.show(checklist(2, {}, { dueOn: '2027-01-27' }));
  assert.equal(view.value('onboarding.dueOn'), '2027-01-28');
  assert.match(view.notice() ?? '', /25 Jan 2027/);
  assert.match(view.notice() ?? '', /27 Jan 2027/);
  assert.match(view.notice() ?? '', /28 Jan 2027/);
  assert.equal(view.buttonDisabled('checklistDates.saveDeadline'), true);
  await view.submit();
  assert.equal(view.calls.length, 1);

  await view.click('checklistReview.confirm');
  await view.submit();
  assert.deepEqual(view.calls.slice(1), [
    {
      action: 'adjustDeadline',
      body: { expectedVersion: 2, activityId: 'laptop', dueOn: '2027-01-28' },
    },
  ]);
  assert.equal(view.saved.length, 1);
});

void test('a date change on an unchanged checklist saves against the reviewed version', async (t) => {
  const view = dateControls(t);
  await view.show(checklist(1));
  await view.click('checklistDates.joining');
  await view.edit('checklistDates.newDate', '2027-02-10');

  assert.equal(view.notice(), undefined);
  await view.submit();
  assert.deepEqual(view.calls, [
    { action: 'changeDate', body: { expectedVersion: 1, date: '2027-02-10' } },
  ]);
  assert.equal(view.saved.length, 1);
});

void test('applying proposed deadlines uses the proposal set that is displayed', async (t) => {
  const view = dateControls(t);
  await view.show(checklist(1, {}, { proposedDueOn: '2027-01-26' }));
  view.remote.version = 3;
  await view.show(checklist(3, {}, { proposedDueOn: '2027-01-27' }));

  await view.click('checklistDates.apply');
  assert.deepEqual(view.calls, [{ action: 'applyDeadlines', body: { expectedVersion: 3 } }]);
  assert.equal(view.saved.length, 1);
});
