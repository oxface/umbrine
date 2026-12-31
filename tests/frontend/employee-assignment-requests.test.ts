import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import ts from 'typescript';
import common from '../../packages/i18n/src/common.en.ts';
import projects from '../../packages/i18n/src/projects.en.ts';

const feature = 'apps/employee/src/features/time-reporting/assignment-requests/';
const root = '/api/organizations/{organizationSlug}/employee/project-assignment-requests';

function moduleAt(path: string, adapters: Record<string, unknown> = {}) {
  const source = new URL(`../../${path}`, import.meta.url);
  const require = createRequire(source);
  const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
    compilerOptions: {
      module: ts.ModuleKind.CommonJS,
      target: ts.ScriptTarget.ES2022,
      jsx: ts.JsxEmit.ReactJSX,
    },
  }).outputText;
  const exports: Record<string, unknown> = {};
  compileFunction(compiled, ['require', 'exports'])(
    (id: string) => (id in adapters ? adapters[id] : require(id)),
    exports,
  );
  return exports;
}

type Item = {
  id: string;
  workDate: string;
  description: string;
  status: 'Pending' | 'Assigned' | 'Declined' | 'Withdrawn';
  decisionNote: string | null;
};
type Page = { PageIndex: number; PageSize: number };

async function screen(t: TestContext) {
  const window = new Window({ url: 'https://employee.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    Element: window.Element,
    IS_REACT_ACT_ENVIRONMENT: true,
  })) {
    originals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }
  query.notifyManager.setScheduler(queueMicrotask);
  const client = new query.QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity } },
  });
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const reactRoot = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    await flush(() => reactRoot.unmount());
    client.clear();
    query.notifyManager.setScheduler((callback) => setTimeout(callback, 0));
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });

  const scope = 'employee-workspace';
  let pending: Item[] = [
    {
      id: 'pending-1',
      workDate: '2035-03-03',
      description: 'Ran a training session',
      status: 'Pending',
      decisionNote: null,
    },
  ];
  let history: Item[] = Array.from({ length: 30 }, (_, index) => ({
    id: `history-${index + 1}`,
    workDate: '2035-03-02',
    description: `Interview ${index + 1}`,
    status: 'Withdrawn',
    decisionNote: null,
  }));
  const reads: { path: string; query?: Page }[] = [];
  const withdrawals: string[] = [];
  const api = moduleAt(feature + 'api.ts', {
    '@umbrine/api-client': {
      parameters: (organizationSlug: string) => ({ path: { organizationSlug } }),
      client: {
        GET: async (
          path: string,
          { params }: { params: { path: { organizationSlug: string }; query?: Page } },
        ) => {
          assert.equal(params.path.organizationSlug, scope);
          reads.push({ path, query: params.query });
          if (path === `${root}/pending`) return pending;
          assert.equal(path, `${root}/history`);
          const { PageIndex, PageSize } = params.query!;
          const offset = PageIndex * PageSize;
          return {
            items: history.slice(offset, offset + PageSize),
            pageIndex: PageIndex,
            pageSize: PageSize,
            totalCount: history.length,
          };
        },
        POST: async (
          path: string,
          { params }: { params: { path: { organizationSlug: string; id: string } } },
        ) => {
          assert.equal(path, `${root}/{id}/withdraw`);
          withdrawals.push(params.path.id);
          const withdrawn = pending.find((item) => item.id === params.path.id)!;
          pending = pending.filter((item) => item.id !== withdrawn.id);
          history = [{ ...withdrawn, status: 'Withdrawn' }, ...history];
          return withdrawn;
        },
      },
    },
  });

  const catalogs: Record<string, unknown> = { common, projects };
  const translations = {
    useTranslation: (namespace: string) => ({
      t: (select: (catalog: unknown) => string) => select(catalogs[namespace]),
    }),
    useLocale: () => 'en',
    formatNumber: (value: number) => String(value),
  };
  const passthrough = ({ children }: { children?: ReactNode }) => children;
  const empty = () => null;
  const Button = ({
    children,
    onClick,
    disabled,
  }: {
    children: ReactNode;
    onClick?: () => void;
    disabled?: boolean;
  }) => createElement('button', { onClick, disabled }, children);
  const ErrorMessage = ({ error }: { error: Error | null }) =>
    error ? createElement('p', { role: 'alert' }, error.message) : null;
  const FieldSelect = ({
    label,
    value,
    options,
    onChange,
  }: {
    label: string;
    value: string;
    options: { label: string; value: string }[];
    onChange: (value: string) => void;
  }) =>
    createElement(
      'select',
      {
        'aria-label': label,
        value,
        onChange: (event: { currentTarget: HTMLSelectElement }) =>
          onChange(event.currentTarget.value),
      },
      options.map((option) =>
        createElement('option', { key: option.value, value: option.value }, option.label),
      ),
    );
  const ui = 'packages/ui/src/components/';
  const QueryContent = moduleAt(ui + 'query-content.tsx', {
    '@umbrine/i18n': translations,
    './button': { Button },
    './error-message': { ErrorMessage },
    './skeleton': { Skeleton: empty },
    './spinner': { Spinner: empty },
  });
  const CollectionPagination = moduleAt(ui + 'collection-pagination.tsx', {
    '@umbrine/i18n': translations,
    './button': { Button },
    './field-select': { FieldSelect },
    '../lib/utils': moduleAt('packages/ui/src/lib/utils.ts'),
  });
  const CollectionResults = moduleAt(ui + 'collection-results.tsx', {
    './button': { Button },
    './table': moduleAt(ui + 'table.tsx'),
  });
  const hooks = moduleAt(feature + 'useMyAssignmentRequests.ts', {
    '@tanstack/react-query': query,
    '@umbrine/api-client': { ApiError: class ApiError extends Error {} },
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'employee' } }) },
    './api': api,
  });
  const History = moduleAt(feature + 'MyAssignmentRequestHistory.tsx', {
    '@umbrine/i18n': translations,
    '@umbrine/ui/components/badge': { Badge: passthrough },
    '@umbrine/ui/components/collection-pagination': CollectionPagination,
    '@umbrine/ui/components/collection-results': CollectionResults,
    '@umbrine/ui/components/empty': { Empty: passthrough, EmptyTitle: passthrough },
    '@umbrine/ui/components/error-message': { ErrorMessage },
    '@umbrine/ui/hooks/use-server-collection': moduleAt(
      'packages/ui/src/hooks/use-server-collection.ts',
    ),
    '@umbrine/ui/lib/collection-table': moduleAt('packages/ui/src/lib/collection-table.ts'),
    './useMyAssignmentRequests': hooks,
  });
  const View = moduleAt(feature + 'MyAssignmentRequests.tsx', {
    'lucide-react': { PlusIcon: empty },
    '@umbrine/i18n': translations,
    '@umbrine/ui/components/badge': { Badge: passthrough },
    '@umbrine/ui/components/button': { Button },
    '@umbrine/ui/components/collection-toolbar': { CollectionToolbar: passthrough },
    '@umbrine/ui/components/error-message': { ErrorMessage },
    '@umbrine/ui/components/query-content': QueryContent,
    './api': api,
    './MyAssignmentRequestHistory': History,
    './RequestAssignmentPanel': { RequestAssignmentPanel: empty },
    './useMyAssignmentRequests': hooks,
  }).MyAssignmentRequests as (props: {
    organizationSlug: string;
    initialDate: string;
  }) => ReactNode;
  await flush(() =>
    reactRoot.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(View, { organizationSlug: scope, initialDate: '2035-03-01' }),
      ),
    ),
  );

  const button = (label: string) =>
    [...container.querySelectorAll('button')].find((item) => item.textContent?.trim() === label);
  return {
    reads,
    withdrawals,
    get text() {
      return container.textContent ?? '';
    },
    historyReads: () => reads.filter((read) => read.path === `${root}/history`),
    pendingReads: () => reads.filter((read) => read.path === `${root}/pending`),
    click: (label: string) =>
      flush(() => {
        const control = button(label);
        assert.ok(control, `Expected ${label} button`);
        assert.equal(control.disabled, false);
        control.click();
      }),
  };
}

void test('employee assignment requests show pending and a server-paged history', async (t) => {
  const view = await screen(t);

  assert.equal(view.pendingReads().length, 1);
  assert.deepEqual(
    view.historyReads().map((read) => read.query),
    [{ PageIndex: 0, PageSize: 25 }],
  );
  assert.ok(view.text.includes(projects.pendingAssignmentRequests));
  assert.ok(view.text.includes('Ran a training session'));
  assert.ok(view.text.includes(projects.assignmentRequestHistory));
  assert.ok(view.text.includes('Interview 25'));
  assert.ok(!view.text.includes('Interview 26'), 'render only the requested history page');

  await view.click('Next');
  assert.deepEqual(view.historyReads().at(-1)?.query, { PageIndex: 1, PageSize: 25 });
  assert.ok(view.text.includes('Interview 26'));
  assert.ok(!view.text.includes('Interview 25'));

  const pendingBefore = view.pendingReads().length;
  const historyBefore = view.historyReads().length;
  await view.click(projects.withdrawAssignmentRequest);
  assert.deepEqual(view.withdrawals, ['pending-1']);
  assert.ok(view.pendingReads().length > pendingBefore, 'withdrawal refreshes pending');
  assert.ok(view.historyReads().length > historyBefore, 'withdrawal refreshes history');
  assert.deepEqual(view.historyReads().at(-1)?.query, { PageIndex: 1, PageSize: 25 });
  assert.ok(view.text.includes(projects.noPendingAssignmentRequests));
  assert.ok(!view.reads.some((read) => read.path === root), 'never read the unbounded list');
});
