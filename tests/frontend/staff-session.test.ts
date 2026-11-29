import assert from 'node:assert/strict';
import test from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, useLayoutEffect, useState, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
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
    (id: string) =>
      id === '@tanstack/react-query' ? query : id in adapters ? adapters[id] : require(id),
    exports,
  );
  return exports;
}

void test('staff identity switches isolate cached reads and reset drafts even with the same display name', async (t) => {
  const window = new Window({ url: 'https://operator.example.test' });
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
    defaultOptions: {
      queries: { retry: false, gcTime: Infinity },
      mutations: { gcTime: Infinity },
    },
  });
  const firstResponse = deferred<{ marker: string }>();
  const secondResponse = deferred<{ marker: string }>();
  let principal = 'staff-one';
  const transport = {
    GET: () => (principal === 'staff-one' ? firstResponse.promise : secondResponse.promise),
    use: () => {},
    eject: () => {},
  };
  const sessionModule = moduleAt('../../packages/auth/src/staff-session.ts', {
    '@umbrine/api-client/operator': { operatorClient: transport },
    '@umbrine/api-client': { createCsrfMiddleware: () => ({}) },
  });
  const configure = sessionModule.configureStaffSession as (
    client: query.QueryClient,
  ) => () => void;
  const useAllowance = moduleAt('../../apps/operator/src/features/allowances/useAllowance.ts', {
    '@umbrine/api-client/operator': { operatorClient: transport },
    '@umbrine/auth/staff': sessionModule,
  }).useAllowance as (
    slug: undefined,
    page: { pageIndex: number; pageSize: number },
    history: boolean,
  ) => {
    query: { data?: { marker: string } };
    canManage: boolean;
  };
  const session = (id: string) => ({
    id,
    name: 'Same staff name',
    csrfToken: 'token',
    canManageAllowances: id === 'staff-one',
  });
  client.setQueryData(['staff-session'], session(principal));
  client.setQueryData(['allowance', principal, 'installation'], { marker: 'private-first' });
  const stop = configure(client);
  let current!: {
    draft: string;
    setDraft: (value: string) => void;
    marker?: string;
    canManage: boolean;
  };
  function Draft() {
    const [draft, setDraft] = useState('');
    const allowance = useAllowance(undefined, { pageIndex: 0, pageSize: 10 }, false);
    useLayoutEffect(() => {
      current = {
        draft,
        setDraft,
        marker: allowance.query.data?.marker,
        canManage: allowance.canManage,
      };
    }, [draft, allowance.query.data?.marker, allowance.canManage]);
    return createElement('output', null, `${draft}:${allowance.query.data?.marker ?? 'loading'}`);
  }
  const empty = () => null;
  const WorkforceShell = moduleAt('../../apps/operator/src/app/WorkforceShell.tsx', {
    './navigation': { workforceNavigation: () => [] },
    '@tanstack/react-router': {
      Outlet: Draft,
      Link: ({ children }: { children: ReactNode }) => createElement('a', null, children),
      useRouter: () => ({}),
      useRouterState: () => '/',
    },
    '@umbrine/app-shell': { AppShell: ({ children }: { children: ReactNode }) => children },
    '@umbrine/app-shell/account-menu': { PortalAccountMenu: empty },
    '@umbrine/app-shell/portal-menu': { PortalNavigationMenu: empty },
    '@umbrine/api-client': { ApiError: class extends Error {} },
    '@umbrine/ui/components/button': { Button: empty },
    '@umbrine/ui/components/error-message': { ErrorMessage: empty },
    '@umbrine/i18n': { useTranslation: () => ({ t: () => '' }) },
    '@umbrine/auth/staff': sessionModule,
  }).WorkforceShell as () => ReactNode;
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    await flush(() => root.unmount());
    stop();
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
      createElement(query.QueryClientProvider, { client }, createElement(WorkforceShell)),
    ),
  );
  await flush(() => current.setDraft('Prior operator draft'));
  assert.equal(current.marker, 'private-first');
  assert.equal(current.canManage, true);
  await flush(() => {
    principal = 'staff-two';
    client.setQueryData(['staff-session'], session(principal));
  });
  assert.equal(current.draft, '', 'local drafts must remount for a new immutable identity');
  assert.equal(current.marker, undefined, 'a new operator must not see the old allowance snapshot');
  assert.equal(current.canManage, false);
  await flush(() => firstResponse.resolve({ marker: 'stale-first' }));
  assert.equal(client.getQueryData(['allowance', 'staff-one', 'installation']), undefined);
  assert.equal(current.marker, undefined, 'an old deferred read must not populate the new scope');
  await flush(() => secondResponse.resolve({ marker: 'private-second' }));
  assert.equal(current.marker, 'private-second');
  assert.equal(current.draft, '');
});
