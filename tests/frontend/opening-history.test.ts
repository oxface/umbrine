import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import { act, createElement, Fragment, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import ts from 'typescript';
import hiring from '../../packages/i18n/src/hiring.en.ts';

type Entry = {
  id: string;
  occurredAt: string;
  actorId: string;
  action: string;
  schemaVersion: number;
  details?: unknown;
};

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

async function renderHistory(t: TestContext, entries: Entry[]) {
  const window = new Window({ url: 'https://hiring.example.test' });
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

  const catalog = hiring as Record<string, string>;
  const { OpeningHistory } = moduleAt(
    'apps/hiring/src/features/openings/editor/OpeningHistory.tsx',
    {
      '@tanstack/react-query': query,
      '@umbrine/auth': { useAccount: () => ({ user: { id: 'reader', displayName: 'Reader' } }) },
      '@umbrine/i18n': {
        useTranslation: () => ({
          t: (select: (keys: Record<string, string>) => string, values?: Record<string, string>) =>
            select(catalog).replace(/\{\{(\w+)\}\}/g, (_, key: string) => values?.[key] ?? ''),
        }),
      },
      '@umbrine/ui/components/audit-history': {
        AuditHistory: ({
          entries: rows,
          renderEvent,
        }: {
          entries?: Entry[];
          renderEvent: (entry: Entry) => { title: string; details?: ReactNode };
        }) =>
          createElement(
            Fragment,
            null,
            rows?.map((entry) => {
              const event = renderEvent(entry);
              return createElement('section', { key: entry.id }, event.title, event.details);
            }),
          ),
      },
      '@umbrine/ui/components/collection-pagination': { CollectionPagination: () => null },
      '../preparation/OpeningPreparationHistory': { OpeningPreparationHistory: () => null },
      '../api': {
        openingsApi: {
          getHistory: async () => ({
            items: entries,
            pageIndex: 0,
            pageSize: 25,
            totalCount: entries.length,
          }),
        },
      },
    },
  ) as { OpeningHistory: (props: Record<string, string>) => ReactNode };

  await flush(() =>
    root.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(OpeningHistory, { organizationSlug: 'organization', slug: 'opening' }),
      ),
    ),
  );
  await flush(() => new Promise((resolve) => setTimeout(resolve, 0)));
  await flush(() => new Promise((resolve) => setTimeout(resolve, 0)));
  return container.querySelectorAll('section');
}

void test('withheld interviewer pool history keeps the event and shows that its details are restricted', async (t) => {
  const sections = await renderHistory(t, [
    {
      id: 'withheld',
      occurredAt: '2026-01-02T00:00:00Z',
      actorId: 'maintainer',
      action: 'opening.interviewer-pool-saved',
      schemaVersion: 1,
      details: null,
    },
    {
      id: 'visible',
      occurredAt: '2026-01-01T00:00:00Z',
      actorId: 'maintainer',
      action: 'opening.interviewer-pool-saved',
      schemaVersion: 1,
      details: { Pool: { Members: [{ PersonId: 'person', DisplayName: 'Pool interviewer' }] } },
    },
  ]);

  assert.equal(sections.length, 2);
  const [withheld, visible] = [...sections].map((section) => section.textContent ?? '');
  assert.match(withheld, new RegExp(hiring['pool.history.saved']));
  assert.match(withheld, new RegExp(hiring['history.detailsWithheld']));
  assert.doesNotMatch(withheld, new RegExp(hiring['pool.empty']));
  assert.match(visible, /Pool interviewer/);
  assert.doesNotMatch(visible, new RegExp(hiring['history.detailsWithheld']));
});
