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

class ApiError extends Error {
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
    (id: string) =>
      id === '@tanstack/react-query' ? query : id in adapters ? adapters[id] : require(id),
    exports,
  );
  return exports;
}

type ShellProps = {
  application: string;
  applications: never[];
  returnUrl: string;
  brand: ReactNode;
  children?: ReactNode;
};

function shell(t: TestContext, kind: 'customer' | 'staff', cached = true) {
  const window = new Window({ url: 'https://shell.example.test' });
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
  const key = [kind === 'customer' ? 'session' : 'staff-session'];
  const session = (id: string, token = 'token') =>
    kind === 'customer'
      ? { user: { id, displayName: 'Same display name' }, csrfToken: token }
      : { id, name: 'Same display name', csrfToken: token };
  let response = session('first');
  let failure: Error | null = null;
  const transport = {
    GET: async () => {
      if (failure) throw failure;
      return response;
    },
  };
  const customerSession = moduleAt('../../packages/auth/src/customer-session.ts', {
    '@umbrine/api-client': { client: transport },
  });
  const account = moduleAt('../../packages/auth/src/index.tsx', {
    './customer-session': customerSession,
  });
  const staffSession = moduleAt('../../packages/auth/src/staff-session.ts', {
    '@umbrine/api-client/operator': { operatorClient: transport },
    '@umbrine/api-client': {},
  });
  if (cached) client.setQueryData(key, response);
  let edit!: (value: string) => void;
  function Draft() {
    const [value, setValue] = useState('Saved value');
    useLayoutEffect(() => {
      edit = setValue;
    }, []);
    return createElement('output', null, value);
  }
  const children = ({ children }: { children?: ReactNode }) => children;
  const empty = () => null;
  const adapters = {
    '@tanstack/react-router': {
      Outlet: Draft,
      Link: children,
      useRouter: () => ({ invalidate: async () => {} }),
      useRouterState: () => '/',
    },
    '@umbrine/api-client': { ApiError },
    '@umbrine/i18n': { useTranslation: () => ({ t: () => 'Translated feedback' }) },
    '@umbrine/ui/components/button': {
      Button: ({ children, onClick }: { children: ReactNode; onClick: () => void }) =>
        createElement('button', { onClick }, children),
      buttonVariants: () => '',
    },
    '@umbrine/ui/components/error-message': {
      ErrorMessage: ({ error }: { error: Error }) =>
        createElement('p', { role: 'alert' }, error.message),
    },
  };
  const AppShell = ({ children, account }: { children: ReactNode; account: ReactNode }) =>
    createElement('main', null, createElement('header', null, account), children);
  const PortalAccountMenu = () => createElement('span', null, 'Account menu');
  const Shell =
    kind === 'customer'
      ? (moduleAt('../../packages/app-shell/src/CustomerShell.tsx', {
          ...adapters,
          '@umbrine/auth': account,
          './AppShell': { AppShell },
          './content-layout': { usePortalContentLayout: () => 'standard' },
          './PortalAccountMenu': { PortalAccountMenu },
          '@umbrine/ui/components/dropdown-menu': {
            DropdownMenu: children,
            DropdownMenuTrigger: children,
            DropdownMenuContent: children,
            DropdownMenuGroup: children,
            DropdownMenuLabel: children,
            DropdownMenuItem: children,
          },
        }).CustomerShell as (props: ShellProps) => ReactNode)
      : (moduleAt('../../apps/operator/src/app/WorkforceShell.tsx', {
          ...adapters,
          '@umbrine/auth/staff': staffSession,
          './navigation': { workforceNavigation: () => [] },
          '@umbrine/app-shell': { AppShell },
          '@umbrine/app-shell/account-menu': { PortalAccountMenu },
          '@umbrine/app-shell/portal-menu': { PortalNavigationMenu: empty },
        }).WorkforceShell as (props: ShellProps) => ReactNode);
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
    render: () =>
      flush(() =>
        root.render(
          createElement(
            query.QueryClientProvider,
            { client },
            createElement(
              Shell,
              { application: 'Hiring', applications: [], returnUrl: '/', brand: null },
              createElement(Draft),
            ),
          ),
        ),
      ),
    edit: (value: string) => flush(() => edit(value)),
    refresh: (error: Error | null) =>
      flush(async () => {
        failure = error;
        await client.refetchQueries({ queryKey: key });
      }),
    setFailure: (error: Error) => {
      failure = error;
    },
    changeIdentity: (id: string, token = 'token') =>
      flush(() => {
        response = session(id, token);
        client.setQueryData(key, response);
      }),
    get draft() {
      return container.querySelector('output')?.textContent;
    },
    get feedback() {
      return container.querySelector('[role=alert]')?.textContent;
    },
    get accountVisible() {
      return container.querySelector('header')?.textContent === 'Account menu';
    },
  };
}

for (const kind of ['customer', 'staff'] as const) {
  void test(`${kind} session refresh preserves dirty editors through transient failures and recovery`, async (t) => {
    const view = shell(t, kind);
    await view.render();
    await view.edit('Unsaved interview notes');
    for (const failure of [
      new Error('Network unavailable'),
      ...[503, 408, 429].map((status) => new ApiError(status)),
    ]) {
      await view.refresh(failure);
      assert.equal(view.feedback, failure.message);
      assert.equal(view.draft, 'Unsaved interview notes');
      assert.equal(view.accountVisible, true);
      await view.refresh(null);
      assert.equal(view.feedback, undefined);
      assert.equal(view.draft, 'Unsaved interview notes');
    }
  });

  void test(`${kind} refused sessions hide protected work until a successful refresh`, async (t) => {
    const view = shell(t, kind);
    await view.render();
    for (const status of [401, 403, 404]) {
      await view.edit('Private draft');
      await view.refresh(new ApiError(status));
      assert.equal(view.draft, undefined);
      assert.equal(view.accountVisible, false);
      await view.refresh(new ApiError(503));
      assert.equal(view.draft, undefined, 'a failed retry must not revive refused cached data');
      assert.equal(view.accountVisible, false);
      await view.refresh(null);
      assert.equal(view.draft, 'Saved value');
      assert.equal(view.accountVisible, true);
    }
  });

  void test(`${kind} initial transient session failure does not expose a workspace`, async (t) => {
    const view = shell(t, kind, false);
    view.setFailure(new ApiError(503));
    await view.render();
    assert.equal(view.feedback, 'HTTP 503');
    assert.equal(view.draft, undefined);
    assert.equal(view.accountVisible, false);
    await view.refresh(null);
    assert.equal(view.draft, 'Saved value');
  });

  void test(`${kind} session token rotation retains drafts and an immutable identity change resets them`, async (t) => {
    const view = shell(t, kind);
    await view.render();
    await view.edit('First account draft');
    await view.changeIdentity('first', 'rotated-token');
    assert.equal(view.draft, 'First account draft');
    await view.refresh(new ApiError(503));
    await view.changeIdentity('second');
    assert.equal(view.draft, 'Saved value');
    assert.equal(view.feedback, undefined);
  });
}
