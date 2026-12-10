import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, useId, useLayoutEffect, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

class ApiError extends Error {
  readonly status = 409;
}
type View = (props: Record<string, unknown>) => ReactNode;
type Field = HTMLElement & { edit: (value: string) => void; disabled: boolean };
function deferred() {
  let resolve!: () => void;
  const promise = new Promise<void>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}
function screen(t: TestContext) {
  const window = new Window({ url: 'https://settings.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    FormData: window.FormData,
    IS_REACT_ACT_ENVIRONMENT: true,
  })) {
    originals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }
  query.notifyManager.setScheduler(queueMicrotask);
  const client = new query.QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity } },
  });
  const registrations = new Set<string>();
  let accepted = true;
  const children = ({ children }: { children?: ReactNode }) => createElement('div', null, children);
  const field = ({
    label,
    value,
    onChange,
    id,
    name,
    disabled,
  }: {
    label?: string;
    value: string;
    onChange: (value: string) => void;
    id?: string;
    name?: string;
    disabled?: boolean;
  }) =>
    createElement('input', {
      'data-field': label ?? id,
      value,
      id,
      name,
      disabled,
      onChange: () => {},
      ref: (element: HTMLInputElement | null) => {
        if (element) (element as unknown as Field).edit = onChange;
      },
    });
  const adapters = {
    '@tanstack/react-query': query,
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'editor' } }) },
    '@umbrine/i18n': {
      formatNumber: String,
      useTranslation: () => ({
        t: (select: (keys: object) => string) => select(new Proxy({}, { get: (_, key) => key })),
      }),
    },
    '@umbrine/ui/components/unsaved-changes': {
      useUnsavedChanges: (dirty: boolean) => {
        const id = useId();
        useLayoutEffect(() => {
          if (dirty) registrations.add(id);
          else registrations.delete(id);
          return () => {
            registrations.delete(id);
          };
        }, [dirty, id]);
      },
      useUnsavedChangesController: () => ({ confirm: async () => accepted }),
    },
    '@umbrine/ui/components/button': {
      Button: ({ children, ...props }: { children?: ReactNode }) =>
        createElement('button', props, children),
    },
    '@umbrine/ui/components/text-field': { TextField: field },
    '@umbrine/ui/components/form-text-field': {
      FormTextField: ({
        field: formField,
        ...props
      }: {
        field: { name: string; state: { value: string }; handleChange: (value: string) => void };
        label: string;
        disabled?: boolean;
      }) =>
        field({
          ...props,
          name: formField.name,
          value: formField.state.value,
          onChange: formField.handleChange,
        }),
    },
    '@umbrine/ui/components/input': {
      Input: (props: Parameters<typeof field>[0] & { onChange: (event: object) => void }) =>
        field({
          ...props,
          onChange: (value) => props.onChange({ currentTarget: { value } }),
        }),
    },
    '@umbrine/ui/components/card': {
      Card: children,
      CardHeader: children,
      CardContent: children,
      CardDescription: children,
    },
    '@umbrine/ui/components/error-message': {
      ErrorMessage: ({ error }: { error?: Error }) =>
        error ? createElement('p', { role: 'alert' }, error.message) : null,
    },
    '@umbrine/ui/components/query-content': {
      QueryContent: ({
        state,
        children,
      }: {
        state: { data?: unknown };
        children: (data: unknown) => ReactNode;
      }) => (state.data === undefined ? null : children(state.data)),
    },
  };
  function moduleAt(path: string, overrides: Record<string, unknown>) {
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
    const imports = { ...adapters, ...overrides };
    compileFunction(compiled, ['require', 'exports'])(
      (id: string) => (id in imports ? imports[id as keyof typeof imports] : require(id)),
      exports,
    );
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
  return {
    client,
    moduleAt,
    render: (View: View, props = {}) =>
      flush(() =>
        root.render(
          createElement(query.QueryClientProvider, { client }, createElement(View, props)),
        ),
      ),
    edit: (label: string, value: string, index = 0) =>
      flush(() => {
        const field = container.querySelectorAll(`[data-field="${label}"]`)[
          index
        ] as unknown as Field;
        if (!field.disabled) field.edit(value);
      }),
    fieldDisabled: (label: string) =>
      (container.querySelector(`[data-field="${label}"]`) as unknown as Field).disabled,
    buttonDisabled: (label: string) =>
      Array.from(container.querySelectorAll('button')).find(
        (button) => button.textContent === label,
      )?.disabled,
    complete: flush,
    value: (label: string, index = 0) =>
      (container.querySelectorAll(`[data-field="${label}"]`)[index] as unknown as HTMLInputElement)
        .value,
    click: (label: string) =>
      flush(() => {
        const button = Array.from(container.querySelectorAll('button')).find(
          (button) => button.textContent === label,
        );
        assert(button, `Expected button ${label}`);
        button.click();
      }),
    submit: (index = 0) =>
      flush(() =>
        container
          .querySelectorAll('form')
          [index]!.dispatchEvent(new window.Event('submit', { bubbles: true, cancelable: true })),
      ),
    refresh: (key: query.QueryKey) => flush(() => client.refetchQueries({ queryKey: key })),
    confirm: (value: boolean) => {
      accepted = value;
    },
    get dirty() {
      return registrations.size > 0;
    },
    get error() {
      return container.querySelector('[role=alert]')?.textContent;
    },
  };
}

void test('criterion defaults retain dirty levels and their version through refresh, conflict and guarded reload', async (t) => {
  const view = screen(t);
  let remote = {
    version: 1,
    levels: [
      { key: 'one', label: 'One' },
      { key: 'two', label: 'Two' },
    ],
  };
  let submittedVersion = 0;
  const api = {
    getScaleDefaults: async () => remote,
    saveScaleDefaults: async (
      _organization: string,
      body: { expectedVersion: number; levels: typeof remote.levels },
    ) => {
      submittedVersion = body.expectedVersion;
      if (body.expectedVersion !== remote.version) throw new ApiError('Defaults changed');
      remote = { version: remote.version + 1, levels: body.levels };
      return remote;
    },
  };
  const hook = view.moduleAt(
    '../../apps/hiring/src/features/criteria/defaults/useCriterionDefaultsEditor.ts',
    { '../api': { api } },
  );
  const View = view.moduleAt(
    '../../apps/hiring/src/features/criteria/defaults/CriterionDefaultsView.tsx',
    {
      './useCriterionDefaultsEditor': hook,
      '../api': { api },
      '../../../shared/access/useHiringPermissions': {
        useHiringPermissions: () => ({ canMaintain: true }),
      },
    },
  ).CriterionDefaultsView as View;
  const key = ['criterion-defaults', 'editor', 'aster'];
  view.client.setQueryData(key, remote);
  await view.render(View, { organizationSlug: 'aster' });
  await view.edit('defaults.level', 'Unsaved level');
  remote = {
    version: 2,
    levels: [
      { key: 'one', label: 'Server level' },
      { key: 'two', label: 'Two' },
    ],
  };
  await view.refresh(key);
  assert.equal(view.value('defaults.level'), 'Unsaved level');
  assert.equal(view.dirty, true);
  await view.click('defaults.save');
  assert.equal(submittedVersion, 1);
  assert.equal(view.error, 'Defaults changed');
  assert.equal(view.value('defaults.level'), 'Unsaved level');
  view.confirm(false);
  await view.click('reload');
  assert.equal(view.value('defaults.level'), 'Unsaved level');
  view.confirm(true);
  await view.click('reload');
  assert.equal(view.value('defaults.level'), 'Server level');
  assert.equal(view.dirty, false);
  await view.edit('defaults.level', 'Accepted change');
  await view.click('defaults.save');
  assert.equal(submittedVersion, 2);
  assert.equal(view.dirty, false);
  remote = {
    version: 4,
    levels: [
      { key: 'one', label: 'Clean refresh' },
      { key: 'two', label: 'Two' },
    ],
  };
  await view.refresh(key);
  assert.equal(view.value('defaults.level'), 'Clean refresh');
});

void test('experience policy retains dirty fields and original revision until explicit conflict recovery', async (t) => {
  const view = screen(t);
  let remote = { revision: 1, activeMonthsPerXp: 6, description: 'Initial policy' };
  let submittedRevision = 0;
  const experienceKey = (user: string, organization: string) => [
    'growth-experience',
    user,
    organization,
  ];
  const experienceApi = {
    policy: async () => remote,
    applyPolicy: async (
      _organization: string,
      body: { expectedRevision: number; activeMonthsPerXp: number; description: string },
    ) => {
      submittedRevision = body.expectedRevision;
      if (body.expectedRevision !== remote.revision) throw new ApiError('Policy changed');
      remote = {
        revision: remote.revision + 1,
        activeMonthsPerXp: body.activeMonthsPerXp,
        description: body.description,
      };
      return remote;
    },
  };
  const View = view.moduleAt('../../apps/growth/src/features/experience/ExperiencePolicy.tsx', {
    './api': { experienceApi, experienceKey },
  }).ExperiencePolicy as View;
  const key = [...experienceKey('editor', 'aster'), 'policy'];
  view.client.setQueryData(key, remote);
  await view.render(View, { organizationSlug: 'aster', userId: 'editor', editable: true });
  await view.edit('policyDescription', 'Unsaved policy');
  remote = { revision: 2, activeMonthsPerXp: 12, description: 'Server policy' };
  await view.refresh(key);
  assert.equal(view.value('policyDescription'), 'Unsaved policy');
  assert.equal(view.value('monthsPerXp'), '6');
  await view.submit();
  assert.equal(submittedRevision, 1);
  assert.equal(view.error, 'Policy changed');
  view.confirm(false);
  await view.click('reload');
  assert.equal(view.value('policyDescription'), 'Unsaved policy');
  view.confirm(true);
  await view.click('reload');
  assert.equal(view.value('policyDescription'), 'Server policy');
  assert.equal(view.value('monthsPerXp'), '12');
  assert.equal(view.dirty, false);
  await view.edit('policyDescription', 'Accepted policy');
  await view.submit();
  assert.equal(submittedRevision, 2);
  assert.equal(view.dirty, false);
  remote = { revision: 4, activeMonthsPerXp: 8, description: 'Clean refresh' };
  await view.refresh(key);
  assert.equal(view.value('policyDescription'), 'Clean refresh');
  assert.equal(view.value('monthsPerXp'), '8');
});

void test('saving an organization name preserves an unsaved address and its conflict version', async (t) => {
  const view = screen(t);
  let remote = {
    id: 'organization',
    name: 'Aster',
    slug: 'aster',
    version: 1,
    canAdminister: true,
  };
  let submittedVersion = 0;
  let readGate: ReturnType<typeof deferred> | undefined;
  const api = {
    organization: async () => {
      await readGate?.promise;
      return remote;
    },
    members: async () => [],
    history: async () => [],
    renameOrganization: async (
      _organization: string,
      body: { name: string; expectedVersion: number },
    ) => {
      submittedVersion = body.expectedVersion;
      if (body.expectedVersion !== remote.version) throw new ApiError('Organization changed');
      remote = { ...remote, version: remote.version + 1, name: body.name };
      return remote;
    },
    changeOrganizationSlug: async (
      _organization: string,
      body: { slug: string; expectedVersion: number },
    ) => {
      submittedVersion = body.expectedVersion;
      if (body.expectedVersion !== remote.version) throw new ApiError('Address changed');
      remote = { ...remote, version: remote.version + 1, slug: body.slug.toLowerCase() };
      return remote;
    },
  };
  const canonicalAddresses: { slug: string; dirty: boolean }[] = [];
  const onCanonicalSlug = (slug: string) => {
    canonicalAddresses.push({ slug, dirty: view.dirty });
  };
  const hook = view.moduleAt(
    '../../apps/organization/src/features/organizations/details/useOrganization.ts',
    {
      '../api': { api },
      '@tanstack/react-router': { useNavigate: () => async () => {} },
      '../calendar/working-calendar-query': { workingCalendarQueryKey: () => ['calendar'] },
    },
  );
  const address = view.moduleAt(
    '../../apps/organization/src/features/organizations/details/OrganizationAddressForm.tsx',
    {},
  );
  const { OrganizationGeneral } = view.moduleAt(
    '../../apps/organization/src/features/organizations/details/OrganizationGeneral.tsx',
    {
      './OrganizationAddressForm': address,
      '../api': { ApiError },
    },
  );
  const useOrganization = hook.useOrganization as (
    organization: string,
    onCanonicalSlug: (slug: string) => void,
  ) => object;
  function View() {
    const state = useOrganization('aster', onCanonicalSlug);
    return createElement(OrganizationGeneral as View, { state });
  }
  const key = ['organization', 'editor', 'aster'];
  view.client.setQueryData(key, remote);
  await view.render(View);
  await view.edit('organization-slug', 'unsaved-address');
  await view.edit('name', 'Renamed organization');
  await view.submit();
  assert.equal(view.value('organization-slug'), 'unsaved-address');
  assert.equal(view.dirty, true);
  await view.submit(1);
  assert.equal(submittedVersion, 1);
  assert.equal(view.error, 'Address changed');
  view.confirm(false);
  await view.click('organizationAddressForm.refreshDetails');
  assert.equal(view.value('organization-slug'), 'unsaved-address');
  view.confirm(true);
  readGate = deferred();
  await view.click('organizationAddressForm.refreshDetails');
  assert.equal(view.fieldDisabled('organization-slug'), true);
  assert.equal(view.buttonDisabled('organizationAddressForm.updateAddress'), true);
  assert.equal(view.buttonDisabled('organizationAddressForm.refreshDetails'), true);
  await view.edit('organization-slug', 'Typing during address reload');
  assert.equal(view.value('organization-slug'), 'unsaved-address');
  await view.complete(() => readGate!.resolve());
  readGate = undefined;
  assert.equal(view.fieldDisabled('organization-slug'), false);
  assert.equal(view.value('organization-slug'), 'aster');
  assert.equal(view.dirty, false);
  await view.edit('organization-slug', 'Accepted-Address');
  await view.submit(1);
  assert.equal(submittedVersion, 2);
  assert.equal(view.value('organization-slug'), 'accepted-address');
  assert.equal(view.dirty, false);
  assert.deepEqual(
    canonicalAddresses,
    [{ slug: 'accepted-address', dirty: false }],
    'canonical navigation must follow accepted address acknowledgement',
  );
  remote = { ...remote, version: 4, name: 'Clean server name' };
  await view.refresh(key);
  assert.equal(view.value('name'), 'Clean server name');
  await view.edit('name', 'Unsaved name');
  remote = { ...remote, version: 5, name: 'Other server name' };
  await view.refresh(key);
  assert.equal(view.value('name'), 'Unsaved name');
  await view.submit();
  assert.equal(submittedVersion, 4);
  assert.equal(view.error, 'Organization changed');
  readGate = deferred();
  await view.click('organizationGeneral.refreshDetails');
  assert.equal(view.fieldDisabled('name'), true);
  assert.equal(view.buttonDisabled('organizationGeneral.saveChanges'), true);
  assert.equal(view.buttonDisabled('organizationGeneral.refreshDetails'), true);
  await view.edit('name', 'Typing during name reload');
  assert.equal(view.value('name'), 'Unsaved name');
  await view.complete(() => readGate!.resolve());
  assert.equal(view.fieldDisabled('name'), false);
  assert.equal(view.value('name'), 'Other server name');
  assert.equal(view.dirty, false);
});

void test('allowance edits retain their original version through refresh and failed reload, then reset after an accepted save', async (t) => {
  const view = screen(t);
  let remote = {
    scope: 'organization:aster',
    policy: { monthlyCalls: 20, monthlyTokens: 200000, version: 1 },
    usage: { month: '2026-11', calls: 0, reservedTokens: 0 },
  };
  let readGate: ReturnType<typeof deferred> | undefined;
  let readFailure: Error | undefined;
  let submittedVersion = 0;
  const transport = {
    GET: async (path: string) => {
      if (!path.endsWith('/allowance')) return { name: 'Aster' };
      const snapshot = remote;
      await readGate?.promise;
      if (readFailure) throw readFailure;
      return snapshot;
    },
    PUT: async (
      _path: string,
      { body }: { body: { monthlyCalls: number; monthlyTokens: number; expectedVersion: number } },
    ) => {
      submittedVersion = body.expectedVersion;
      if (body.expectedVersion !== remote.policy.version) throw new ApiError('Allowance changed');
      remote = {
        ...remote,
        policy: {
          monthlyCalls: body.monthlyCalls,
          monthlyTokens: body.monthlyTokens,
          version: remote.policy.version + 1,
        },
      };
      return remote;
    },
  };
  const staff = {
    useStaffSession: () => ({ data: { id: 'staff-one', canManageAllowances: true } }),
  };
  const hook = view.moduleAt('../../apps/operator/src/features/allowances/useAllowance.ts', {
    '@umbrine/api-client/operator': { operatorClient: transport },
    '@umbrine/auth/staff': staff,
  });
  const children = ({ children }: { children?: ReactNode }) => children;
  const empty = () => null;
  const editor = view.moduleAt('../../apps/operator/src/features/allowances/AllowanceEditor.tsx', {
    '@umbrine/api-client': { ApiError },
    '@umbrine/ui/components/badge': { Badge: children },
    '@umbrine/ui/components/progress': { Progress: empty },
    '@umbrine/ui/components/record-panel': {
      RecordPanel: ({ children, footer }: { children: ReactNode; footer: ReactNode }) =>
        createElement('section', null, children, footer),
    },
    '@umbrine/ui/components/alert-dialog': {
      AlertDialog: ({ open, children }: { open: boolean; children: ReactNode }) =>
        open ? children : null,
      AlertDialogContent: children,
      AlertDialogHeader: children,
      AlertDialogTitle: children,
      AlertDialogDescription: children,
      AlertDialogFooter: children,
      AlertDialogAction: empty,
      AlertDialogCancel: empty,
    },
  });
  const { AllowanceView } = view.moduleAt(
    '../../apps/operator/src/features/allowances/AllowanceView.tsx',
    {
      './useAllowance': hook,
      './AllowanceEditor': editor,
      '@umbrine/auth/staff': staff,
      '@tanstack/react-router': { Link: children },
      '@umbrine/ui/components/badge': { Badge: children },
      '@umbrine/ui/components/record-tabs': {
        RecordTabs: ({ items }: { items: { content: ReactNode }[] }) => items[0]!.content,
      },
      '@umbrine/ui/components/audit-history': { AuditHistory: empty },
      '@umbrine/ui/components/collection-pagination': { CollectionPagination: empty },
      '../operations/ExpertPublishingView': { ExpertPublishingView: empty },
      '../operations/InferenceRunsView': { InferenceRunsView: empty },
      '../operations/OperatorSupportView': { OperatorSupportView: empty },
      '../organizations/OrganizationAvailabilityView': { OrganizationAvailabilityView: empty },
    },
  );
  const key = ['allowance', 'staff-one', 'organization', 'aster'];
  await view.render(AllowanceView as View, { slug: 'aster' });
  await view.click('editLimits');
  await view.edit('calls', '25');
  await view.edit('reason', 'Unsaved trial');
  remote = { ...remote, policy: { ...remote.policy, monthlyCalls: 30, version: 2 } };
  await view.refresh(key);
  assert.equal(view.value('calls'), '25', 'a background policy refresh must preserve dirty fields');
  await view.submit();
  assert.equal(submittedVersion, 1, 'editing must retain the version originally reviewed');
  assert.equal(view.error, 'Allowance changed');
  view.confirm(false);
  await view.click('reload');
  assert.equal(view.value('calls'), '25');

  view.confirm(true);
  readGate = deferred();
  readFailure = new Error('Policy unavailable');
  await view.click('reload');
  assert.equal(view.fieldDisabled('calls'), true);
  await view.edit('calls', 'Typing during reload');
  assert.equal(view.value('calls'), '25');
  await view.complete(() => readGate!.resolve());
  assert.equal(view.error, 'Policy unavailable');
  assert.equal(view.dirty, true);
  assert.equal(view.value('calls'), '25');
  assert.equal(
    view.buttonDisabled('save'),
    true,
    'failed reload must retain the stale-version refusal',
  );

  readGate = undefined;
  readFailure = undefined;
  await view.click('reload');
  assert.equal(view.value('calls'), '30');
  assert.equal(view.value('reason'), '');
  assert.equal(view.dirty, false);
  await view.edit('calls', '40');
  await view.edit('reason', 'Approved trial');
  readFailure = new Error('Refresh unavailable');
  await view.submit();
  assert.equal(submittedVersion, 2);
  assert.equal(
    view.dirty,
    false,
    'an accepted save clears the reason and advances the form baseline',
  );
  assert.equal(
    view.buttonDisabled('save'),
    undefined,
    'an accepted save closes the bounded editor',
  );
  await view.click('editLimits');
  assert.equal(
    view.value('calls'),
    '40',
    'the accepted policy survives a failed follow-up refresh',
  );
  assert.equal(view.value('reason'), '');
});
