import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';
import messages from '../../packages/i18n/src/hiring.en.ts';

const { QueryClient, QueryClientProvider, notifyManager } = query;
type Person = { id: string; label: string; description?: string };
type Pool = { version: number; members: { personId: string }[]; coverage: [] };

// Compiles a portal module and resolves its relative feature imports with the same adapters.
function moduleAt(source: URL, adapters: Record<string, unknown>): Record<string, unknown> {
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
    if (id.startsWith('./')) return moduleAt(new URL(`${id}.ts`, source), adapters);
    return require(id);
  }, exports);
  return exports;
}

function registrationScreen(t: TestContext, outcome: Promise<Pool>) {
  const window = new Window({ url: 'https://hiring.example.test' });
  const globals = Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    IS_REACT_ACT_ENVIRONMENT: true,
  });
  const originals = globals.map(
    ([key]) => [key, Object.getOwnPropertyDescriptor(globalThis, key)] as const,
  );
  for (const [key, value] of globals)
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  notifyManager.setScheduler(queueMicrotask);

  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const poolKey = ['opening-interviewer-pool', 'maintainer', 'organization', 'opening'];
  client.setQueryData(poolKey, { version: 3, members: [], coverage: [] });
  const invalidated: unknown[][] = [];
  t.mock.method(client, 'invalidateQueries', (filters: { queryKey: unknown[] }) => {
    invalidated.push(filters.queryKey);
    return Promise.resolve();
  });
  const api = {
    registrationCandidates: t.mock.fn(() =>
      Promise.resolve({ items: [], pageIndex: 0, pageSize: 25, totalCount: 0 }),
    ),
    register: t.mock.fn(() => Promise.resolve({ personSlug: 'registered' })),
    getPool: t.mock.fn(() => Promise.resolve({ version: 3, members: [], coverage: [] })),
    savePool: t.mock.fn(() => Promise.resolve({ version: 4, members: [], coverage: [] })),
    registerForOpening: t.mock.fn(
      (_organization: string, _opening: string, _request: unknown) => outcome,
    ),
  };
  let pick!: (person: Person) => void;
  const content = ({ children }: { children?: ReactNode }) => children;
  const adapters: Record<string, unknown> = {
    'lucide-react': { UserPlusIcon: () => null },
    '@tanstack/react-query': query,
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'maintainer' } }) },
    '@umbrine/i18n': {
      useTranslation: () => ({
        t: (select: (all: typeof messages) => string) => select(messages),
      }),
    },
    '@umbrine/ui/hooks/use-debounced-value': { useDebouncedValue: (value: string) => value },
    '@umbrine/ui/components/sheet': {
      Sheet: content,
      SheetContent: content,
      SheetHeader: content,
      SheetTitle: content,
      SheetDescription: content,
    },
    '@umbrine/ui/components/button': { Button: 'button' },
    '@umbrine/ui/components/error-message': {
      ErrorMessage: ({ error }: { error: Error | null }) =>
        error ? createElement('p', { role: 'alert' }, error.message) : null,
    },
    '@/shared/people/PagedPersonPicker': {
      PagedPersonPicker: ({ onSelect }: { onSelect: (person: Person) => void }) => {
        pick = onSelect;
        return null;
      },
    },
    './api': { interviewersApi: api },
  };
  const { InterviewerRegistration } = moduleAt(
    new URL(
      '../../apps/hiring/src/features/interviewers/InterviewerRegistration.tsx',
      import.meta.url,
    ),
    adapters,
  ) as { InterviewerRegistration: (props: Record<string, unknown>) => ReactNode };
  const onRegistered = t.mock.fn();
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  t.after(async () => {
    await act(async () => root.unmount());
    client.clear();
    notifyManager.setScheduler((callback) => setTimeout(callback, 0));
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  const props = {
    organizationSlug: 'organization',
    opening: { slug: 'opening', poolVersion: 3 },
    onClose: () => undefined,
    onRegistered,
  };
  const button = (text: string) => {
    const match = [...window.document.querySelectorAll('button')].find(
      (element) => element.textContent === text,
    );
    assert.ok(match, `button ${text}`);
    return match;
  };
  return {
    api,
    client,
    poolKey,
    invalidated,
    onRegistered,
    text: () => container.textContent ?? '',
    render: () =>
      act(async () =>
        root.render(
          createElement(
            QueryClientProvider,
            { client },
            createElement(InterviewerRegistration, props),
          ),
        ),
      ),
    select: (person: Person) => act(async () => pick(person)),
    submit: () =>
      act(async () => {
        button(messages['pool.registerAndAdd']).click();
        await outcome.catch(() => undefined);
      }),
  };
}

void test('register and add sends one atomic Opening command for every selected person', async (t) => {
  const pool = { version: 4, members: [{ personId: 'ann' }, { personId: 'bob' }], coverage: [] };
  const screen = registrationScreen(t, Promise.resolve(pool as Pool));
  await screen.render();
  await screen.select({ id: 'ann', label: 'Ann' });
  await screen.select({ id: 'bob', label: 'Bob' });

  await screen.submit();

  assert.deepEqual(
    screen.api.registerForOpening.mock.calls.map((call) => call.arguments),
    [['organization', 'opening', { expectedVersion: 3, personIds: ['ann', 'bob'] }]],
  );
  assert.equal(screen.api.register.mock.callCount(), 0);
  assert.equal(screen.api.getPool.mock.callCount(), 0);
  assert.equal(screen.api.savePool.mock.callCount(), 0);
  assert.deepEqual(screen.client.getQueryData(screen.poolKey), pool);
  assert.ok(
    screen.invalidated.some((key) => key[0] === 'interviewer-registry'),
    'registry refreshes after the committed registration',
  );
  assert.equal(screen.onRegistered.mock.callCount(), 1);
});

void test('a refused register and add shows the failure and keeps the selection without partial refreshes', async (t) => {
  const refused = Promise.reject(new Error('The interviewer pool changed.'));
  refused.catch(() => undefined);
  const screen = registrationScreen(t, refused);
  await screen.render();
  await screen.select({ id: 'ann', label: 'Ann' });
  await screen.select({ id: 'bob', label: 'Bob' });

  await screen.submit();

  assert.equal(screen.api.registerForOpening.mock.callCount(), 1);
  assert.equal(screen.api.register.mock.callCount(), 0);
  assert.equal(screen.api.savePool.mock.callCount(), 0);
  assert.equal(screen.onRegistered.mock.callCount(), 0);
  assert.match(screen.text(), /The interviewer pool changed\./);
  assert.match(screen.text(), /Ann/);
  assert.match(screen.text(), /Bob/);
  // Nothing was committed, so only the pool is refreshed for a retry against its new version.
  assert.deepEqual(screen.invalidated, [screen.poolKey]);
  assert.equal(
    (screen.client.getQueryData(screen.poolKey) as Pool).version,
    3,
    'the cached pool is not replaced by a partial result',
  );
});
