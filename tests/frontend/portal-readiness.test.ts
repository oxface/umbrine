import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { act, createElement, useLayoutEffect } from 'react';
import { createRoot } from 'react-dom/client';
import { Window } from 'happy-dom';
import {
  MutationObserver,
  QueryClient,
  QueryClientProvider,
  QueryObserver,
  notifyManager,
} from '@tanstack/react-query';
import {
  clearPortalSaved,
  createPortalMutationCache,
  currentPortalActivity,
  useInitialQueryCount,
} from '../../packages/app-shell/src/portal-readiness.ts';

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

void test('saved feedback starts after asynchronous acknowledgement finishes, for its full display window', async (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] });
  clearPortalSaved();
  const entered = deferred<void>();
  const finish = deferred<void>();
  const client = new QueryClient({
    mutationCache: createPortalMutationCache(() => {}),
    defaultOptions: { mutations: { gcTime: Infinity } },
  });
  const observer = new MutationObserver(client, {
    mutationFn: async () => 'stored',
    onSuccess: async () => {
      entered.resolve();
      await finish.promise;
    },
  });
  const completed = observer.mutate();
  try {
    await entered.promise;
    assert.equal(observer.getCurrentResult().isPending, true);
    t.mock.timers.tick(5000);
    finish.resolve();
    await completed;
    assert.equal(
      currentPortalActivity().saved,
      true,
      'saved feedback must survive a slow acknowledgement',
    );
    t.mock.timers.tick(3999);
    assert.equal(currentPortalActivity().saved, true);
    t.mock.timers.tick(1);
    assert.equal(currentPortalActivity().saved, false);
  } finally {
    finish.resolve();
    await completed;
    clearPortalSaved();
    client.clear();
  }
});

function screen(t: TestContext, client?: QueryClient) {
  const window = new Window({ url: 'https://readiness.example.test' });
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
  notifyManager.setScheduler(queueMicrotask);
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  let pending = -1;
  function View() {
    const value = useInitialQueryCount();
    useLayoutEffect(() => {
      pending = value;
    }, [value]);
    return createElement('output', null, value);
  }
  const stops: (() => void)[] = [];
  t.after(async () => {
    await act(() => Promise.resolve(root.unmount()));
    stops.forEach((stop) => stop());
    client?.clear();
    notifyManager.setScheduler((callback) => setTimeout(callback, 0));
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  return {
    get pending() {
      return pending;
    },
    render: () =>
      flush(() =>
        root.render(
          client
            ? createElement(QueryClientProvider, { client }, createElement(View))
            : createElement(View),
        ),
      ),
    observe: async (observer: { subscribe: (listener: () => void) => () => void }) => {
      const stop = observer.subscribe(() => {});
      stops.push(stop);
      await flush(() => {});
      return () => flush(stop);
    },
    flush,
  };
}

void test('screen readiness waits for every active first read and releases each completed read', async (t) => {
  const client = new QueryClient({
    defaultOptions: { queries: { gcTime: Infinity, retry: false } },
  });
  const view = screen(t, client);
  const first = deferred<unknown>();
  const second = deferred<unknown>();
  await view.render();
  await view.observe(
    new QueryObserver(client, { queryKey: ['first'], queryFn: () => first.promise }),
  );
  const stop = await view.observe(
    new QueryObserver(client, { queryKey: ['second'], queryFn: () => second.promise }),
  );
  assert.equal(view.pending, 2);
  await view.flush(() => first.resolve('loaded'));
  assert.equal(view.pending, 1);
  await stop();
  assert.equal(view.pending, 0, 'an unmounted query must not block another screen');
  second.resolve('unused');
});

void test('cached refreshes, disabled reads, prefetch and declared background work do not block screens', async (t) => {
  const client = new QueryClient({
    defaultOptions: { queries: { gcTime: Infinity, retry: false } },
  });
  const view = screen(t, client);
  const done = deferred<unknown>();
  await view.render();
  await view.observe(
    new QueryObserver(client, {
      queryKey: ['cached'],
      initialData: 'visible',
      queryFn: () => done.promise,
    }),
  );
  await view.observe(
    new QueryObserver(client, {
      queryKey: ['disabled'],
      enabled: false,
      queryFn: () => done.promise,
    }),
  );
  await view.observe(
    new QueryObserver(client, {
      queryKey: ['background'],
      meta: { screenReadiness: 'background' },
      queryFn: () => done.promise,
    }),
  );
  const prefetch = client.query({ queryKey: ['prefetch'], queryFn: () => done.promise });
  await view.flush(() => {});
  assert.equal(view.pending, 0);
  await view.flush(() => done.resolve('complete'));
  await prefetch;
});

void test('failed first reads settle into error UI instead of leaving permanent loading', async (t) => {
  const client = new QueryClient({
    defaultOptions: { queries: { gcTime: Infinity, retry: false } },
  });
  const view = screen(t, client);
  await view.render();
  await view.observe(
    new QueryObserver(client, {
      queryKey: ['failed'],
      queryFn: async () => {
        throw new Error('Read failed');
      },
    }),
  );
  assert.equal(view.pending, 0);
  assert.equal(client.getQueryState(['failed'])?.status, 'error');
});

void test('static public screens do not require a query provider', async (t) => {
  const view = screen(t);
  await view.render();
  assert.equal(view.pending, 0);
});

void test('work completions and failed saves never announce a successful save', async () => {
  const errors: Error[] = [];
  const client = new QueryClient({
    mutationCache: createPortalMutationCache((error) => errors.push(error)),
    defaultOptions: { mutations: { gcTime: Infinity } },
  });
  clearPortalSaved();
  try {
    await new MutationObserver(client, {
      meta: { activity: 'work' },
      mutationFn: async () => 'done',
    }).mutate();
    assert.equal(currentPortalActivity().saved, false);
    const error = new Error('Save failed');
    await assert.rejects(
      new MutationObserver(client, {
        mutationFn: async () => {
          throw error;
        },
      }).mutate(),
    );
    assert.deepEqual(errors, [error]);
    assert.equal(currentPortalActivity().saved, false);
  } finally {
    clearPortalSaved();
    client.clear();
  }
});
