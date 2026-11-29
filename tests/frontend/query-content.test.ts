import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, useLayoutEffect, useState, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

class ReadError extends Error {
  readonly status: number;
  constructor(status: number) {
    super(`HTTP ${status}`);
    this.status = status;
  }
}

function moduleAt(path: string, adapters: Record<string, unknown>) {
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
  compileFunction(compiled, ['require', 'exports'])(
    (id: string) => (id in adapters ? adapters[id] : require(id)),
    exports,
  );
  return exports;
}

function screen(t: TestContext, protectedCache = false) {
  const window = new Window({ url: 'https://records.example.test' });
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
  const createPortalQueryClient = moduleAt('../../packages/app-shell/src/query-client.ts', {
    './query-meta': {},
    './portal-readiness': { createPortalMutationCache: () => new query.MutationCache() },
    '@umbrine/ui/components/notifications': { notifyRequestError: () => {} },
  }).createPortalQueryClient as () => query.QueryClient;
  const client = protectedCache
    ? createPortalQueryClient()
    : new query.QueryClient({
        defaultOptions: { queries: { retry: false, gcTime: Infinity } },
      });
  let failure: Error | null = null;
  let scope = 'first';
  let current!: query.UseQueryResult<string>;
  let edit!: (value: string) => void;
  let mounts = 0;
  function Draft({ record }: { record: string }) {
    const [value, setValue] = useState(record);
    useLayoutEffect(() => {
      mounts++;
      edit = setValue;
    }, []);
    return createElement('output', null, value);
  }
  const empty = () => null;
  const adapters: Record<string, unknown> = {
    '@umbrine/i18n': { useTranslation: () => ({ t: () => 'Retry' }) },
    './button': { Button: empty },
    './error-message': { ErrorMessage: empty },
    './skeleton': { Skeleton: empty },
    './spinner': { Spinner: empty },
  };
  const QueryContent = moduleAt('../../packages/ui/src/components/query-content.tsx', adapters)
    .QueryContent as (props: {
    state: query.UseQueryResult<string>;
    loading: string;
    children: (record: string) => ReactNode;
  }) => ReactNode;
  function View() {
    const selected = scope;
    current = query.useQuery({
      queryKey: ['record', selected],
      queryFn: async () => {
        if (failure) throw failure;
        return `${selected} saved fields`;
      },
    });
    return createElement(QueryContent, {
      state: current,
      loading: 'Loading',
      // Node's strip-only runner cannot parse JSX; createElement's child argument excludes render functions.
      // oxlint-disable-next-line react/no-children-prop
      children: (record) => createElement(Draft, { record, key: selected }),
    });
  }
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  const render = () =>
    flush(() =>
      root.render(createElement(query.QueryClientProvider, { client }, createElement(View))),
    );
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
    render,
    unmount: () => flush(() => root.render(null)),
    remount: async () => {
      await flush(() => root.render(null));
      await render();
    },
    edit: (value: string) => flush(() => edit(value)),
    lateWrite: (value: string) => flush(() => client.setQueryData(['record', scope], value)),
    removeCached: () => flush(() => client.removeQueries({ queryKey: ['record', scope] })),
    refresh: (error: Error | null) =>
      flush(async () => {
        failure = error;
        await current.refetch();
      }),
    select: async (next: string, error: Error | null, cached = false) => {
      failure = error;
      scope = next;
      if (cached) client.setQueryData(['record', next], `${next} cached fields`);
      await render();
    },
    get draft() {
      return container.querySelector('output')?.textContent;
    },
    get mounts() {
      return mounts;
    },
    get cached() {
      return client.getQueryData(['record', scope]);
    },
    get queryState() {
      return client.getQueryState(['record', scope]);
    },
    get readErrorStatus() {
      const error = client.getQueryState(['record', scope])?.error;
      assert.ok(error instanceof ReadError);
      return error.status;
    },
  };
}

void test('transient read failures preserve mounted drafts before access is refused', async (t) => {
  const view = screen(t);
  await view.render();
  await view.edit('Unsaved fields');
  for (const error of [
    new Error('Network unavailable'),
    ...[503, 408, 429].map((status) => new ReadError(status)),
  ]) {
    await view.refresh(error);
    assert.equal(view.draft, 'Unsaved fields');
    assert.equal(view.mounts, 1);
    await view.refresh(null);
    assert.equal(view.draft, 'Unsaved fields');
  }
});

void test('a refused record stays hidden through failed retries until an authorized read succeeds', async (t) => {
  const view = screen(t);
  await view.render();
  for (const status of [401, 403, 404]) {
    await view.edit('Private unsaved fields');
    await view.refresh(new ReadError(status));
    assert.equal(view.draft, undefined);
    assert.equal(
      view.cached,
      'first saved fields',
      'Query retains the earlier successful snapshot',
    );
    const mounts = view.mounts;
    for (const error of [
      new Error('Network unavailable'),
      ...[503, 408, 429].map((status) => new ReadError(status)),
    ]) {
      await view.refresh(error);
      assert.equal(view.draft, undefined);
      assert.equal(view.mounts, mounts, 'failed retries must never remount protected content');
    }
    await view.refresh(null);
    assert.equal(view.draft, 'first saved fields');
  }
});

void test('changing records after refusal requires a successful snapshot for the selected query', async (t) => {
  const view = screen(t);
  await view.render();
  await view.refresh(new ReadError(403));
  await view.select('second', new ReadError(503));
  assert.equal(view.draft, undefined);
  await view.refresh(null);
  assert.equal(view.draft, 'second saved fields');
  await view.refresh(new ReadError(403));
  await view.select('third', null, true);
  assert.equal(view.draft, 'third cached fields');
  await view.refresh(null);
  assert.equal(
    view.draft,
    'third cached fields',
    'background refresh preserves the mounted editor',
  );
});

void test('the shared portal cache discards refused snapshots across failed retries and remounts', async (t) => {
  const view = screen(t, true);
  await view.render();
  for (const status of [400, 401, 403, 404, 409, 422]) {
    await view.edit('Private unsaved fields');
    await view.refresh(new ReadError(status));
    assert.equal(view.draft, undefined);
    assert.equal(view.cached, undefined);
    assert.equal(view.queryState?.status, 'error');
    assert.equal(view.readErrorStatus, status);
    assert.equal(view.queryState?.dataUpdatedAt, 0);
    await view.refresh(new ReadError(503));
    await view.remount();
    assert.equal(view.draft, undefined);
    assert.equal(view.cached, undefined);
    assert.equal(view.readErrorStatus, 503);
    await view.select('other', null);
    assert.equal(view.draft, 'other saved fields');
    await view.select('first', new Error('Network unavailable'));
    assert.equal(view.draft, undefined);
    await view.refresh(null);
    assert.equal(view.draft, 'first saved fields');
  }
});

void test('the shared portal cache retains drafts and snapshots through transient read failures', async (t) => {
  const view = screen(t, true);
  await view.render();
  await view.edit('Unsaved fields');
  for (const error of [
    new Error('Network unavailable'),
    ...[503, 408, 429].map((status) => new ReadError(status)),
  ]) {
    await view.refresh(error);
    assert.equal(view.draft, 'Unsaved fields');
    assert.equal(view.cached, 'first saved fields');
    assert.equal(view.mounts, 1);
  }
});

void test('late write acknowledgements cannot revive a refused read before a successful fetch', async (t) => {
  const view = screen(t, true);
  await view.render();
  await view.refresh(new ReadError(403));
  const mounts = view.mounts;
  await view.lateWrite('Private late write');
  assert.equal(view.cached, undefined);
  assert.equal(view.draft, undefined);
  assert.equal(view.mounts, mounts, 'write acknowledgement must never remount refused content');
  assert.equal(view.readErrorStatus, 403);
  await view.refresh(new ReadError(503));
  await view.lateWrite('Another private late write');
  await view.remount();
  assert.equal(view.cached, undefined);
  assert.equal(view.draft, undefined);
  assert.equal(view.readErrorStatus, 503);
  await view.refresh(null);
  assert.equal(view.draft, 'first saved fields');
  await view.lateWrite('Write after authorized read');
  assert.equal(view.cached, 'Write after authorized read');
});

void test('removing a refused query cannot admit a delayed write that recreates the same identity', async (t) => {
  const view = screen(t, true);
  await view.render();
  await view.refresh(new ReadError(403));
  await view.unmount();
  await view.removeCached();
  assert.equal(Boolean(view.queryState), false);
  await view.lateWrite('Private write after query removal');
  assert.equal(view.cached, undefined);
  assert.equal(view.queryState?.status, 'error');
  assert.equal(view.readErrorStatus, 403);
  await view.render();
  assert.equal(view.draft, undefined);
  await view.refresh(new ReadError(503));
  await view.remount();
  assert.equal(view.draft, undefined);
  await view.refresh(null);
  assert.equal(view.draft, 'first saved fields');
  assert.equal(view.cached, 'first saved fields');
});
