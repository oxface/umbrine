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
import performanceReviews from '../../packages/i18n/src/performance-reviews.en.ts';

const schedule = 'apps/growth/src/features/performance-reviews/schedule/';
const root = '/api/organizations/{organizationSlug}/growth/performance-reviews/recurrence';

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

type Keys = {
  all: (userId: string, organizationSlug: string) => readonly unknown[];
  settings: (userId: string, organizationSlug: string) => readonly unknown[];
  assigned: (userId: string, organizationSlug: string) => readonly unknown[];
  assignedPage: (
    userId: string,
    organizationSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) => readonly unknown[];
  person: (userId: string, organizationSlug: string, personSlug: string) => readonly unknown[];
  calendar: (userId: string, organizationSlug: string, month?: string) => readonly unknown[];
};

async function scheduleScreen(t: TestContext, personSlug: string) {
  const window = new Window({ url: 'https://growth.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    Element: window.Element,
    HTMLElement: window.HTMLElement,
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
  const renderErrors: unknown[] = [];
  const reactRoot = createRoot(container as unknown as HTMLElement, {
    onUncaughtError: (error) => renderErrors.push(error),
  });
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

  const requests: string[] = [];
  const api = moduleAt(schedule + 'api.ts', {
    '@umbrine/api-client': {
      client: {
        GET: async (path: string, { params }: { params: { path: { personSlug?: string } } }) => {
          requests.push(path);
          if (path === `${root}/settings`)
            return {
              enabled: true,
              intervalMonths: 12,
              preparationLeadMonths: 2,
              careerLevels: [],
            };
          if (path === `${root}/assigned`) return { items: [], totalCount: 0 };
          if (path === `${root}/assigned/{personSlug}`)
            throw Object.assign(new Error(`Person ${params.path.personSlug} was not found`), {
              status: 404,
            });
          throw new Error(`Unexpected request ${path}`);
        },
      },
    },
  });

  const catalogs: Record<string, Record<string, string>> = { common, performanceReviews };
  const translations = {
    useTranslation: (namespace: string) => ({
      t: (select: (catalog: Record<string, string>) => string) => select(catalogs[namespace]),
    }),
    useLocale: () => 'en',
  };
  const passthrough = ({ children }: { children?: ReactNode }) => children ?? null;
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
  const ErrorMessage = ({ error }: { error: Error }) =>
    createElement('p', { role: 'alert' }, error.message);
  const RecordPanel = ({ title, children }: { title: string; children: ReactNode }) =>
    createElement(
      'section',
      { 'aria-label': 'record panel' },
      createElement('h2', null, title),
      children,
    );
  const ui = 'packages/ui/src/components/';
  const QueryContent = moduleAt(ui + 'query-content.tsx', {
    '@umbrine/i18n': translations,
    './button': { Button },
    './error-message': { ErrorMessage },
    './skeleton': { Skeleton: empty },
    './spinner': { Spinner: empty },
  });
  const shared = {
    '@tanstack/react-query': query,
    '@tanstack/react-router': { Link: passthrough, useNavigate: () => () => undefined },
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'reviewer' } }) },
    '@umbrine/i18n': translations,
    '@umbrine/ui/components/badge': { Badge: passthrough },
    '@umbrine/ui/components/button': { Button, buttonVariants: () => '' },
    '@umbrine/ui/components/error-message': { ErrorMessage },
    '@umbrine/ui/components/query-content': QueryContent,
    '@umbrine/ui/components/record-panel': { RecordPanel },
    '@umbrine/ui/components/save-status': { SaveStatus: empty },
    './api': api,
  };
  const ScheduledReviewPanel = moduleAt(schedule + 'ScheduledReviewPanel.tsx', {
    ...shared,
    '@umbrine/ui/components/form-text-field': { FormTextField: empty },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: empty },
    './CadenceAssignmentField': { CadenceAssignmentField: empty },
  });
  const View = moduleAt(schedule + 'ReviewScheduleView.tsx', {
    ...shared,
    '@umbrine/ui/components/checkbox': { Checkbox: empty },
    '@umbrine/ui/components/collection-pagination': { CollectionPagination: empty },
    '@umbrine/ui/components/collection-results': { CollectionResults: empty },
    '@umbrine/ui/components/collection-toolbar': { CollectionToolbar: passthrough },
    '@umbrine/ui/lib/collection-table': moduleAt('packages/ui/src/lib/collection-table.ts'),
    './RecurrenceSettingsPanel': { RecurrenceSettingsPanel: empty },
    './ScheduledReviewPanel': ScheduledReviewPanel,
    './ReviewMeetingPlanner': { ReviewMeetingPlanner: empty },
    './ReviewMeetingCalendarView': { ReviewMeetingCalendarView: empty },
  }).ReviewScheduleView as (props: {
    organizationSlug: string;
    canPrepare: boolean;
    canConfigure: boolean;
    personSlug?: string;
    onPerson: (personSlug?: string) => void;
  }) => ReactNode;

  await flush(() =>
    reactRoot.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(View, {
          organizationSlug: 'acme',
          canPrepare: true,
          canConfigure: true,
          personSlug,
          onPerson: () => undefined,
        }),
      ),
    ),
  );
  // Let the person read settle after the settings-dependent panel mounts.
  await flush(() => new Promise((resolve) => setTimeout(resolve, 0)));

  return {
    renderErrors,
    requests,
    get text() {
      return container.textContent ?? '';
    },
    get panel() {
      return container.querySelector('section[aria-label="record panel"]');
    },
  };
}

void test('a schedule deep link for person "settings" keeps the settings and shows not found', async (t) => {
  const view = await scheduleScreen(t, 'settings');

  assert.deepEqual(view.renderErrors, [], 'the person panel must not read the settings entry');
  assert.ok(view.text.includes('Default every {{interval}} mo.'), 'settings summary stays visible');
  assert.ok(view.text.includes(performanceReviews.emptyReviewSchedule), 'schedule stays visible');
  assert.ok(view.requests.includes(`${root}/assigned/{personSlug}`), 'the person is requested');
  const panel = view.panel;
  assert.ok(panel, 'the person panel is shown');
  assert.equal(panel.querySelector('h2')?.textContent, performanceReviews.reviewSchedule);
  assert.equal(panel.querySelector('[role="alert"]')?.textContent, 'Person settings was not found');
});

void test('schedule keys keep caller-supplied values disjoint from fixed kinds', () => {
  const keys = moduleAt(schedule + 'api.ts', {
    '@umbrine/api-client': { client: {} },
  }).reviewScheduleKeys as Keys;
  assert.ok(keys, 'schedule key builder is exported');
  const fixed = (month?: string) => [
    keys.settings('reviewer', 'acme'),
    keys.assigned('reviewer', 'acme'),
    keys.assignedPage('reviewer', 'acme', { pageIndex: 0, pageSize: 25 }),
    keys.calendar('reviewer', 'acme', month),
  ];

  for (const slug of ['settings', 'assigned', 'calendar', 'person', 'page']) {
    const person = keys.person('reviewer', 'acme', slug);
    for (const other of [...fixed(), ...fixed(slug)]) {
      assert.notEqual(
        query.hashKey(person),
        query.hashKey(other),
        `${slug} aliases ${String(other)}`,
      );
      assert.equal(
        query.partialMatchKey(other, person),
        false,
        `${slug} is matched by ${String(other)}`,
      );
      assert.equal(query.partialMatchKey(person, other), false, `${slug} matches ${String(other)}`);
    }
    assert.equal(query.partialMatchKey(person, keys.all('reviewer', 'acme')), true);
  }

  assert.equal(
    query.hashKey(keys.calendar('reviewer', 'acme')),
    query.hashKey(keys.calendar('reviewer', 'acme', undefined)),
  );
  assert.equal(
    query.partialMatchKey(
      keys.assignedPage('reviewer', 'acme', { pageIndex: 2, pageSize: 10 }),
      keys.assigned('reviewer', 'acme'),
    ),
    true,
    'invalidating the assigned list refreshes every page',
  );
});
