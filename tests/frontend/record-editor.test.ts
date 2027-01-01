import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, useLayoutEffect } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

type RecordSnapshot = { version: number; name: string };
type Values = { name: string };
type Editor = {
  form: { state: { values: Values }; setFieldValue: (field: 'name', value: string) => void };
  values: Values;
  record: RecordSnapshot;
  dirty: boolean;
  save: { mutateAsync: (values: Values) => Promise<unknown> };
  reload: { mutateAsync: () => Promise<unknown> };
  replaceFromSavedRecord: (result: RecordSnapshot, snapshot?: Values) => Promise<void>;
};
function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

function screen(t: TestContext, editable = false) {
  const window = new Window({ url: 'https://editor.example.test' });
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
  const client = new query.QueryClient({ defaultOptions: { mutations: { gcTime: Infinity } } });
  const loadHook = (path: string) => {
    const source = new URL(path, import.meta.url);
    const require = createRequire(source);
    const exports: Record<string, unknown> = {};
    const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
      compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
    }).outputText;
    compileFunction(compiled, ['require', 'exports'])((id: string): unknown => {
      if (id === '@tanstack/react-query') return query;
      if (id === '@umbrine/ui/components/unsaved-changes') return { useUnsavedChanges: () => {} };
      if (id === './use-refresh-phase')
        return loadHook('../../packages/ui/src/hooks/use-refresh-phase.ts');
      return require(id);
    }, exports);
    return exports;
  };
  const useRecordEditor = loadHook('../../packages/ui/src/hooks/use-record-editor.ts')
    .useRecordEditor as (options: object) => Editor;
  const initial: RecordSnapshot = { version: 1, name: 'Initial' };
  const result: RecordSnapshot = { version: 2, name: 'Applied' };
  const loaded = deferred<RecordSnapshot>();
  const stored = deferred<RecordSnapshot>();
  const refreshed = deferred<void>();
  let accepted = () => {};
  // The editor refreshes its history once it has accepted a record and before React draws it.
  t.mock.method(client, 'invalidateQueries', () => {
    accepted();
    accepted = () => {};
    return refreshed.promise;
  });
  const saves = t.mock.fn((_values: Values) => stored.promise);
  const key = ['record', 'reviewer', 'organization'];
  client.setQueryData(key, initial);
  let current!: Editor;
  function View() {
    const value = useRecordEditor({
      initial,
      editable,
      queryKey: key,
      historyKey: ['history'],
      valuesOf: ({ name }: RecordSnapshot) => ({ name }),
      loadRecord: () => loaded.promise,
      saveRecord: saves,
    });
    useLayoutEffect(() => {
      current = value;
    }, [value]);
    return createElement('output', null, value.values.name);
  }
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    refreshed.resolve();
    loaded.resolve(result);
    stored.resolve(result);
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
    get editor() {
      return current;
    },
    client,
    key,
    result,
    loaded,
    stored,
    refreshed,
    saves,
    flush,
    editOnceAccepted: (name: string) => {
      accepted = () => current.form.setFieldValue('name', name);
    },
    edit: (name: string) => flush(() => current.form.setFieldValue('name', name)),
    render: () =>
      flush(() =>
        root.render(createElement(query.QueryClientProvider, { client }, createElement(View))),
      ),
  };
}

void test('Apply retains typing since the clean request snapshot and acknowledges its saved revision', async (t) => {
  const view = screen(t);
  await view.render();
  const requestSnapshot = view.editor.form.state.values;
  await view.edit('Typed while applying');
  view.refreshed.resolve();
  await view.flush(() => view.editor.replaceFromSavedRecord(view.result, requestSnapshot));
  assert.equal(view.editor.values.name, 'Typed while applying');
  assert.equal(view.editor.record.version, 2);
  assert.equal(view.editor.dirty, true);
});

void test('clean assistant replacement applies before related invalidations finish and retains later typing', async (t) => {
  const view = screen(t);
  await view.render();
  let pending!: Promise<void>;
  await view.flush(() => {
    pending = view.editor.replaceFromSavedRecord(view.result);
  });
  assert.equal(view.editor.values.name, 'Applied');
  assert.equal(view.editor.dirty, false);
  await view.edit('Typed during refresh');
  await view.flush(() => view.refreshed.resolve());
  await pending;
  assert.equal(view.editor.values.name, 'Typed during refresh');
  assert.equal(view.editor.dirty, true);
});

void test('nested assistant callbacks using the default saved expectation retain newer unsaved fields', async (t) => {
  const view = screen(t);
  await view.render();
  await view.edit('New local work');
  view.refreshed.resolve();
  await view.flush(() => view.editor.replaceFromSavedRecord(view.result));
  assert.equal(view.editor.values.name, 'New local work');
  assert.equal(view.editor.record.version, 2);
  assert.equal(view.editor.dirty, true);
});

for (const newerTyping of [false, true]) {
  void test(`reload discards its dirty request snapshot and preserves later typing: ${newerTyping}`, async (t) => {
    const view = screen(t);
    await view.render();
    await view.edit('Intentionally discarded draft');
    let pending!: Promise<unknown>;
    await view.flush(() => {
      pending = view.editor.reload.mutateAsync();
    });
    if (newerTyping) await view.edit('Typed after requesting reload');
    await view.flush(() => view.loaded.resolve(view.result));
    assert.equal(
      view.editor.values.name,
      newerTyping ? 'Typed after requesting reload' : 'Applied',
    );
    assert.equal(view.editor.dirty, newerTyping);
    await view.flush(() => view.refreshed.resolve());
    await pending;
  });
}

void test('an old Apply response cannot regress a newer acknowledged save, cached version or dirty fields', async (t) => {
  const view = screen(t);
  await view.render();
  const requestSnapshot = view.editor.form.state.values;
  await view.edit('Newer saved fields');
  view.refreshed.resolve();
  view.stored.resolve({ version: 3, name: 'Newer saved fields' });
  await view.flush(() => view.editor.save.mutateAsync(view.editor.form.state.values));
  assert.equal(view.editor.record.version, 3);
  assert.equal(view.editor.dirty, false);
  await view.edit('Even newer unsaved fields');
  await view.flush(() => view.editor.replaceFromSavedRecord(view.result, requestSnapshot));
  assert.equal(view.editor.record.version, 3);
  assert.equal(view.editor.values.name, 'Even newer unsaved fields');
  assert.equal(view.editor.dirty, true);
  assert.equal(view.client.getQueryData<RecordSnapshot>(view.key)?.version, 3);
});

void test('a newer saved revision accepted during cancellation supersedes an earlier Apply response', async (t) => {
  const view = screen(t);
  await view.render();
  const requestSnapshot = view.editor.form.state.values;
  const cancelled = deferred<void>();
  let cancellations = 0;
  t.mock.method(view.client, 'cancelQueries', () =>
    ++cancellations === 1 ? cancelled.promise : Promise.resolve(),
  );
  let pending!: Promise<void>;
  await view.flush(() => {
    pending = view.editor.replaceFromSavedRecord(view.result, requestSnapshot);
  });
  await view.edit('Saved while cancellation settled');
  view.refreshed.resolve();
  view.stored.resolve({ version: 3, name: 'Saved while cancellation settled' });
  await view.flush(() => view.editor.save.mutateAsync(view.editor.form.state.values));
  await view.edit('Newest local work');
  await view.flush(() => cancelled.resolve());
  await pending;
  assert.equal(view.editor.record.version, 3);
  assert.equal(view.editor.values.name, 'Newest local work');
  assert.equal(view.editor.dirty, true);
  assert.equal(view.client.getQueryData<RecordSnapshot>(view.key)?.version, 3);
});

for (const { change, accept } of [
  {
    change: 'a save',
    accept: async (view: ReturnType<typeof screen>) => {
      await view.edit('Submitted');
      view.stored.resolve({ version: 2, name: 'Submitted' });
      await view.flush(() => view.editor.save.mutateAsync(view.editor.form.state.values));
    },
  },
  {
    change: 'a save that the server changed',
    accept: async (view: ReturnType<typeof screen>) => {
      await view.edit(' Submitted');
      view.stored.resolve({ version: 2, name: 'Submitted' });
      await view.flush(() => view.editor.save.mutateAsync(view.editor.form.state.values));
    },
  },
  {
    change: 'a reload',
    accept: async (view: ReturnType<typeof screen>) => {
      view.loaded.resolve(view.result);
      await view.flush(() => view.editor.reload.mutateAsync());
    },
  },
  {
    change: 'an applied proposal',
    accept: (view: ReturnType<typeof screen>) =>
      view.flush(() => view.editor.replaceFromSavedRecord(view.result)),
  },
]) {
  void test(`an edit between accepting ${change} and drawing it stays and is saved next`, async (t) => {
    const view = screen(t, true);
    await view.render();
    view.refreshed.resolve();
    view.editOnceAccepted('Typed before the page was drawn');
    await accept(view);
    assert.equal(view.editor.values.name, 'Typed before the page was drawn');
    assert.equal(view.editor.record.version, 2);
    assert.equal(view.editor.dirty, true);

    view.saves.mock.resetCalls();
    view.saves.mock.mockImplementation((values) => Promise.resolve({ version: 3, ...values }));
    await view.flush(() => new Promise((resolve) => setTimeout(resolve, 800)));
    assert.deepEqual(
      view.saves.mock.calls.map((call) => call.arguments[0]),
      [{ name: 'Typed before the page was drawn' }],
    );
    assert.equal(view.editor.values.name, 'Typed before the page was drawn');
    assert.equal(view.editor.dirty, false);
  });
}

void test('a save without a newer edit shows the values that the server changed', async (t) => {
  const view = screen(t);
  await view.render();
  await view.edit(' Submitted');
  view.refreshed.resolve();
  view.stored.resolve({ version: 2, name: 'Submitted' });
  await view.flush(() => view.editor.save.mutateAsync(view.editor.form.state.values));
  assert.equal(view.editor.values.name, 'Submitted');
  assert.equal(view.editor.dirty, false);
});
