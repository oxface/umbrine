import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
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

// Compiles a feature module; relative TypeScript imports without an adapter compile with the same adapters.
function moduleAt(url: URL, adapters: Record<string, unknown>): Record<string, unknown> {
  const require = createRequire(url);
  const compiled = ts.transpileModule(readFileSync(url, 'utf8'), {
    compilerOptions: {
      module: ts.ModuleKind.CommonJS,
      target: ts.ScriptTarget.ES2022,
      jsx: ts.JsxEmit.ReactJSX,
    },
  }).outputText;
  const exports: Record<string, unknown> = {};
  compileFunction(compiled, ['require', 'exports'])((id: string) => {
    if (id in adapters) return adapters[id];
    if (id.startsWith('.'))
      for (const extension of ['.ts', '.tsx']) {
        const local = new URL(id + extension, url);
        if (existsSync(local)) return moduleAt(local, adapters);
      }
    return require(id);
  }, exports);
  return exports;
}

class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

type Body = {
  expectedVersion: number | string;
  approverUserId?: string;
  consolidatorUserId?: string;
  coordinatorUserIds?: string[];
  reason: string;
};

const reviewId = 'review-1';
const reviewQuery = ['growth-performance-review', 'reviewer', 'acme', reviewId];

function review(version: number, approverUserId: string) {
  return {
    id: reviewId,
    version,
    preparation: {
      consolidatorUserId: 'user-b',
      approverUserId,
      coordinatorUserIds: [] as string[],
      skills: [{ skillSlug: 'ability', revision: 1, targetLevelKey: 'advanced', pointKeys: [] }],
    },
    stages: [{ key: 'assessment', name: 'Assessment' }],
    participants: [],
    skills: [{ skillSlug: 'ability', name: 'Ability' }],
  };
}

async function coordinationScreen(t: TestContext) {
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

  const requests: Body[] = [];
  let conflict = false;
  let closed = 0;
  const api = {
    performanceApi: {
      candidates: async () => [
        { userId: 'user-a', name: 'Avery' },
        { userId: 'user-b', name: 'Blake' },
        { userId: 'user-c', name: 'Casey' },
      ],
      responsibilities: async (_organization: string, _id: string, body: Body) => {
        requests.push(body);
        if (conflict) throw new ApiError(409, 'This record changed. Refresh before trying again.');
        return review(Number(body.expectedVersion) + 1, body.approverUserId ?? '');
      },
    },
  };

  const catalogs: Record<string, Record<string, string>> = { common, performanceReviews };
  const translations = {
    useTranslation: (namespace: string) => ({
      t: (select: (catalog: Record<string, string>) => string) => select(catalogs[namespace]),
    }),
  };
  const empty = () => null;
  const passthrough = ({ children }: { children?: ReactNode }) => children ?? null;
  let changeReason: ((value: string) => void) | undefined;
  const Coordination = moduleAt(
    new URL(
      '../../apps/growth/src/features/performance-reviews/ReviewCoordination.tsx',
      import.meta.url,
    ),
    {
      '@tanstack/react-query': query,
      '@umbrine/api-client': { ApiError },
      '@umbrine/i18n': translations,
      'lucide-react': new Proxy({}, { get: () => empty }),
      '@umbrine/ui/components/button': {
        Button: ({
          children,
          onClick,
          disabled,
        }: {
          children: ReactNode;
          onClick?: () => void;
          disabled?: boolean;
        }) => createElement('button', { onClick, disabled }, children),
      },
      '@umbrine/ui/components/text-field': {
        TextField: ({
          label,
          value,
          onChange,
        }: {
          label: string;
          value: string;
          onChange: (value: string) => void;
        }) => {
          changeReason = onChange;
          return createElement('textarea', { 'aria-label': label, value, readOnly: true });
        },
      },
      '@umbrine/ui/components/field-select': {
        FieldSelect: ({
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
          ),
      },
      '@umbrine/ui/components/checkbox': {
        Checkbox: ({
          checked,
          onCheckedChange,
        }: {
          checked: boolean;
          onCheckedChange: (value: boolean) => void;
        }) =>
          createElement('input', {
            type: 'checkbox',
            checked,
            onChange: () => onCheckedChange(!checked),
          }),
      },
      '@umbrine/ui/components/record-panel': { RecordPanel: passthrough },
      '@umbrine/ui/components/record-tabs': {
        RecordTabs: ({
          items,
        }: {
          items: { value: string; label: string; content: ReactNode }[];
        }) =>
          items.map((item) =>
            createElement('section', { key: item.value, 'aria-label': item.label }, item.content),
          ),
      },
      '@umbrine/ui/components/query-content': {
        QueryContent: ({
          state,
          children,
        }: {
          state: { data: unknown };
          children: (data: unknown) => ReactNode;
        }) => (state.data === undefined ? null : children(state.data)),
      },
      '@umbrine/ui/components/error-message': {
        ErrorMessage: ({ error }: { error: Error | null }) =>
          error ? createElement('p', { role: 'alert' }, error.message) : null,
      },
      '@umbrine/ui/components/workflow-notice': {
        WorkflowNotice: ({
          title,
          children,
          action,
        }: {
          title: string;
          children: ReactNode;
          action?: ReactNode;
        }) =>
          createElement(
            'div',
            { role: 'status' },
            createElement('h4', null, title),
            children,
            action,
          ),
      },
      '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: empty },
      './api': api,
      './ReviewScopePicker': { ReviewScopePicker: empty },
    },
  ).ReviewCoordination as (props: {
    organizationSlug: string;
    userId: string;
    review: ReturnType<typeof review>;
    onClose: () => void;
  }) => ReactNode;

  const render = (current: ReturnType<typeof review>) =>
    flush(() =>
      root.render(
        createElement(
          query.QueryClientProvider,
          { client },
          createElement(Coordination, {
            organizationSlug: 'acme',
            userId: 'reviewer',
            review: current,
            onClose: () => closed++,
          }),
        ),
      ),
    );
  const responsibilities = () => {
    const section = container.querySelector(
      `section[aria-label="${performanceReviews.responsibilities}"]`,
    );
    assert.ok(section, 'responsibilities tab is rendered');
    return section;
  };
  const control = <T>(selector: string) => {
    const element = container.querySelector(selector);
    assert.ok(element, `Expected ${selector}`);
    return element as T;
  };
  const save = () => {
    const button = [...responsibilities().querySelectorAll('button')].find(
      (item) => item.textContent?.trim() === performanceReviews.save,
    );
    assert.ok(button, 'responsibilities save button');
    return button;
  };

  client.setQueryData(reviewQuery, review(1, 'user-a'));
  await render(review(1, 'user-a'));
  return {
    client,
    requests,
    render,
    save,
    get closed() {
      return closed;
    },
    failWithConflict: () => {
      conflict = true;
    },
    approver: () =>
      control<HTMLSelectElement>(`select[aria-label="${performanceReviews.approver}"]`).value,
    reason: () =>
      control<HTMLTextAreaElement>(`textarea[aria-label="${performanceReviews.returnReason}"]`)
        .value,
    coordinator: (name: string) => {
      const label = [...responsibilities().querySelectorAll('label')].find((item) =>
        item.textContent?.includes(name),
      );
      assert.ok(label, `coordinator ${name}`);
      return label.querySelector('input') as unknown as HTMLInputElement;
    },
    notice: () => container.querySelector('[role="status"]')?.textContent ?? '',
    type: (reason: string) =>
      flush(() => {
        assert.ok(changeReason, 'reason field is rendered');
        changeReason(reason);
      }),
    click: (element: { click: () => void }) => flush(() => element.click()),
    clickButton: (label: string) =>
      flush(() => {
        const button = [...container.querySelectorAll('button')].find(
          (item) => item.textContent?.trim() === label,
        );
        assert.ok(button, `Expected ${label} button`);
        button.click();
      }),
  };
}

void test('a touched coordination form never saves stale assignments with a newer version', async (t) => {
  const screen = await coordinationScreen(t);
  await screen.type('Rebalance reviewers');
  await screen.click(screen.coordinator('Casey'));
  assert.equal(screen.coordinator('Casey').checked, true);

  // Another coordinator changed the approver to Casey (version 2) while this form was open.
  await screen.render(review(2, 'user-c'));
  await screen.click(screen.save());

  assert.equal(
    screen.requests.some(
      (body) => String(body.expectedVersion) === '2' && body.approverUserId === 'user-a',
    ),
    false,
    'stale approver Avery must not be saved against version 2',
  );
  assert.ok(
    screen.requests.every((body) => String(body.expectedVersion) === '1'),
    'any save stays bound to the opened version',
  );
  assert.ok(screen.notice().includes(performanceReviews.coordinationChanged));
  assert.equal(screen.save().disabled, true);

  await screen.clickButton(performanceReviews.loadLatest);
  assert.equal(screen.notice(), '');
  assert.equal(screen.approver(), 'user-c');
  assert.equal(screen.coordinator('Casey').checked, false, 'stale edits are dropped');
  assert.equal(screen.reason(), 'Rebalance reviewers', 'the typed reason is kept');
  await screen.click(screen.save());
  assert.deepEqual(screen.requests.at(-1), {
    expectedVersion: 2,
    reason: 'Rebalance reviewers',
    consolidatorUserId: 'user-b',
    approverUserId: 'user-c',
    coordinatorUserIds: [],
  });
});

void test('an untouched coordination form rebases to the newer review', async (t) => {
  const screen = await coordinationScreen(t);
  await screen.type('Confirm responsibilities');
  assert.equal(screen.approver(), 'user-a');

  await screen.render(review(2, 'user-c'));
  assert.equal(screen.notice(), '');
  assert.equal(screen.approver(), 'user-c');
  assert.equal(screen.reason(), 'Confirm responsibilities');
  await screen.click(screen.save());

  assert.deepEqual(screen.requests, [
    {
      expectedVersion: 2,
      reason: 'Confirm responsibilities',
      consolidatorUserId: 'user-b',
      approverUserId: 'user-c',
      coordinatorUserIds: [],
    },
  ]);
});

void test('a coordination conflict refreshes the review and keeps the form', async (t) => {
  const screen = await coordinationScreen(t);
  await screen.type('Rebalance reviewers');
  await screen.click(screen.coordinator('Casey'));
  screen.failWithConflict();
  await screen.click(screen.save());

  assert.equal(screen.requests.length, 1);
  assert.equal(screen.closed, 0);
  assert.equal(screen.client.getQueryState(reviewQuery)?.isInvalidated, true);
  assert.equal(screen.reason(), 'Rebalance reviewers');
  assert.equal(screen.coordinator('Casey').checked, true);
});
