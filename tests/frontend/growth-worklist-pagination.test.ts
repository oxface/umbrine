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
import assessmentHistory from '../../packages/i18n/src/assessment-history.en.ts';
import common from '../../packages/i18n/src/common.en.ts';
import performanceReviews from '../../packages/i18n/src/performance-reviews.en.ts';

const worklists = [
  {
    name: 'baseline confirmations',
    view: 'assessment-history/BaselineConfirmationQueue.tsx',
    component: 'BaselineConfirmationQueue',
    api: 'assessment-history/baseline-api.ts',
    apiImport: './baseline-api',
    endpoint: 'baseline-confirmations',
    empty: assessmentHistory.baselineQueueEmpty,
  },
  {
    name: 'performance reviews',
    view: 'performance-reviews/PerformanceReviewList.tsx',
    component: 'PerformanceReviewList',
    api: 'performance-reviews/api.ts',
    apiImport: './api',
    endpoint: 'performance-reviews',
    empty: performanceReviews.empty,
  },
];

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

async function screen(t: TestContext, worklist: (typeof worklists)[number]) {
  const window = new Window({ url: 'https://growth.example.test' });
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

  const scope = 'assigned-workspace';
  const rows = Array.from({ length: 26 }, (_, index) => ({
    id: String(index),
    title: `Work item ${index + 1}`,
    sourceSkillName: `Work item ${index + 1}`,
    person: { name: 'Employee' },
    state: 'Draft',
    status: 'Pending',
    assessedOn: '2026-01-01',
  }));
  let totalCount = 0;
  let failure: number | undefined;
  type Page = { pageIndex: number; pageSize: number };
  const requests: Page[] = [];
  const api = moduleAt(`apps/growth/src/features/${worklist.api}`, {
    '@umbrine/api-client': {
      client: {
        GET: async (
          path: string,
          { params }: { params: { path: { organizationSlug: string }; query: Page } },
        ) => {
          assert.equal(path, `/api/organizations/{organizationSlug}/growth/${worklist.endpoint}`);
          assert.equal(params.path.organizationSlug, scope);
          const { pageIndex, pageSize } = params.query;
          requests.push(params.query);
          if (failure) throw Object.assign(new Error(`HTTP ${failure}`), { status: failure });
          const offset = pageIndex * pageSize;
          return { items: rows.slice(0, totalCount).slice(offset, offset + pageSize), totalCount };
        },
      },
    },
  });

  const catalogs: Record<string, Record<string, string>> = {
    common,
    assessmentHistory,
    performanceReviews,
  };
  const translations = {
    useTranslation: (namespace: string) => ({
      t: (select: (catalog: Record<string, string>) => string) => select(catalogs[namespace]),
    }),
    useLocale: () => 'en',
    formatNumber: (value: number) => String(value),
  };
  const passthrough = ({ children }: { children: ReactNode }) => children;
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
  const View = moduleAt(`apps/growth/src/features/${worklist.view}`, {
    '@tanstack/react-query': query,
    '@tanstack/react-router': {
      Link: ({ children }: { children?: ReactNode }) => createElement('a', null, children),
      useNavigate: empty,
    },
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'reviewer' } }) },
    '@umbrine/app-shell/help': { ContextHelp: empty },
    '@umbrine/i18n': translations,
    '@umbrine/ui/components/badge': { Badge: passthrough },
    '@umbrine/ui/components/button': { Button },
    '@umbrine/ui/components/collection-pagination': CollectionPagination,
    '@umbrine/ui/components/collection-results': CollectionResults,
    '@umbrine/ui/components/collection-toolbar': { CollectionToolbar: passthrough },
    '@umbrine/ui/components/error-message': { ErrorMessage },
    '@umbrine/ui/components/field-select': { FieldSelect },
    '@umbrine/ui/components/page-layout': { PageLayout: passthrough },
    '@umbrine/ui/components/query-content': QueryContent,
    '@umbrine/ui/components/record-panel': { RecordPanel: empty },
    '@umbrine/ui/lib/collection-table': moduleAt('packages/ui/src/lib/collection-table.ts'),
    [worklist.apiImport]: api,
    './BaselineReviewPanel': { BaselineReviewPanel: empty },
  })[worklist.component] as (props: { organizationSlug: string; canPrepare: boolean }) => ReactNode;
  await flush(() =>
    root.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(View, { organizationSlug: scope, canPrepare: false }),
      ),
    ),
  );

  const button = (label: string) =>
    [...container.querySelectorAll('button')].find((item) => item.textContent?.trim() === label);
  return {
    button,
    get text() {
      return container.textContent;
    },
    get alert() {
      return container.querySelector('[role="alert"]')?.textContent;
    },
    get lastRequest() {
      return requests.at(-1);
    },
    refresh: (count: number, error?: number) =>
      flush(() => {
        totalCount = count;
        failure = error;
        return client.refetchQueries({ type: 'active' });
      }),
    click: (label: string) =>
      flush(() => {
        const control = button(label);
        assert.ok(control, `Expected ${label} button`);
        assert.equal(control.disabled, false);
        control.click();
      }),
    changePageSize: (size: string) =>
      flush(() => {
        const select = container.querySelector('select');
        assert.ok(select);
        select.value = size;
        select.dispatchEvent(new window.Event('change', { bubbles: true }));
      }),
  };
}

for (const worklist of worklists) {
  void test(`${worklist.name} can return to the first page after a shrinking refetch`, async (t) => {
    const view = await screen(t, worklist);
    const back = 'Back to first page';
    assert.ok(view.text.includes(worklist.empty));
    assert.equal(view.button(back), undefined);

    await view.refresh(26);
    await view.changePageSize('10');
    await view.click('Next');
    assert.deepEqual(view.lastRequest, { pageIndex: 1, pageSize: 10 });
    assert.ok(view.text.includes('Work item 11'));

    await view.refresh(8, 503);
    assert.equal(view.alert, 'HTTP 503');
    assert.ok(view.text.includes('Work item 11'), 'keep the last authorized result');
    assert.equal(view.button(back), undefined);

    await view.refresh(8);
    assert.deepEqual(view.lastRequest, { pageIndex: 1, pageSize: 10 });
    assert.equal(view.alert, undefined);
    assert.ok(!view.text.includes('Work item 11'));
    assert.ok(view.button(back), 'empty later pages must offer a way back');
    assert.ok(view.text.includes('No results on this page.'));
    assert.ok(!view.text.includes(worklist.empty));
    assert.equal(view.button('Next'), undefined, 'do not display an invalid page range');

    await view.refresh(8, 403);
    assert.equal(view.alert, 'HTTP 403');
    assert.equal(view.button(back), undefined);
    assert.ok(!view.text.includes('No results on this page.'));
    assert.ok(!view.text.includes(worklist.empty));
    await view.refresh(8, 503);
    assert.equal(view.alert, 'HTTP 503');
    assert.equal(view.button(back), undefined, 'a failed retry must not revive refused data');

    await view.refresh(0);
    assert.deepEqual(view.lastRequest, { pageIndex: 1, pageSize: 10 });
    assert.ok(view.text.includes(worklist.empty), 'zero eligible work is not an out-of-range page');
    assert.equal(view.button(back), undefined);

    await view.refresh(8);
    await view.click(back);
    assert.deepEqual(view.lastRequest, { pageIndex: 0, pageSize: 10 });
    assert.ok(view.text.includes('Work item 8'));
    assert.ok(!view.text.includes('Work item 9'));
    assert.equal(view.button(back), undefined);
  });
}
