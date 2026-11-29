import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, useLayoutEffect } from 'react';
import { createRoot } from 'react-dom/client';
import * as query from '@tanstack/react-query';
const { QueryClient, QueryClientProvider, notifyManager } = query;
import { Window } from 'happy-dom';
import ts from 'typescript';

type Content = { name: string };
type RecordSnapshot = {
  version: number;
  draft?: Content;
  content?: Content;
  context?: string;
};
type Editor = {
  form: {
    state: { values: { content: Content; context?: string } };
    setFieldValue: (field: string, value: string) => void;
  };
  content: Content;
  context?: string;
  dirty: boolean;
  record: RecordSnapshot;
  save: { mutateAsync: (request: unknown) => Promise<unknown> };
  reload: { mutateAsync: () => Promise<unknown> };
  replaceFromSavedRecord: (result: RecordSnapshot, snapshot: unknown) => Promise<void>;
};

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

function screen(t: TestContext, kind: 'opening' | 'blueprint') {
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
  notifyManager.setScheduler(queueMicrotask);
  const client = new QueryClient({ defaultOptions: { mutations: { gcTime: Infinity } } });
  const response = deferred<RecordSnapshot>();
  const stored = deferred<RecordSnapshot>();
  const refreshed = deferred<void>();
  const invalidation = t.mock.method(client, 'invalidateQueries', () => refreshed.promise);
  const source = new URL(
    kind === 'opening'
      ? '../../apps/hiring/src/features/openings/editor/useOpeningEditor.ts'
      : '../../apps/hiring/src/features/openings/blueprint/useOpeningBlueprintEditor.ts',
    import.meta.url,
  );
  // Execute the real hook with transport/auth adapters; Node does not load the portal's JSX graph.
  const require = createRequire(source);
  const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
  }).outputText;
  const exports: Record<string, (...args: unknown[]) => Editor> = {};
  compileFunction(compiled, ['require', 'exports'])((id: string) => {
    if (id === '@tanstack/react-query') return query;
    if (id === '@umbrine/auth') return { useAccount: () => ({ user: { id: 'reviewer' } }) };
    if (id === '@umbrine/ui/components/unsaved-changes') return { useUnsavedChanges: () => {} };
    if (id === '../../workflows/api') return { openingWorkflowKey: () => ['workflow'] };
    if (id === '../api' || id === './api')
      return {
        openingsApi: { get: () => response.promise, saveDraft: () => stored.promise },
        blueprintApi: { get: () => response.promise, save: () => stored.promise },
      };
    return require(id);
  }, exports);
  const content = { name: 'Initial', description: '', sections: [], totalMinutes: null };
  const initial =
    kind === 'opening'
      ? { slug: 'opening', version: 1, sourceVersion: 'source', draft: content }
      : {
          openingSlug: 'opening',
          version: 1,
          sourceVersion: 'source',
          content,
          context: 'Initial context',
        };
  const result: RecordSnapshot =
    kind === 'opening'
      ? { ...initial, version: 2, draft: { ...content, name: 'Reloaded' } }
      : {
          ...initial,
          version: 2,
          content: { ...content, name: 'Reloaded' },
          context: 'Reloaded context',
        };
  let current!: Editor;
  function View() {
    const value =
      kind === 'opening'
        ? exports.useOpeningEditor('organization', 'opening', initial, false)
        : exports.useOpeningBlueprintEditor('organization', initial, false);
    useLayoutEffect(() => {
      current = value;
    }, [value]);
    return createElement('output', null, value.content.name);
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
    response.resolve(result);
    stored.resolve(result);
    await flush(() => root.unmount());
    client.clear();
    notifyManager.setScheduler((callback) => setTimeout(callback, 0));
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
    result,
    client,
    stored,
    response,
    refreshed,
    invalidation,
    flush,
    render: () =>
      flush(() => root.render(createElement(QueryClientProvider, { client }, createElement(View)))),
    edit: (name: string) => flush(() => current.form.setFieldValue('content.name', name)),
    save: () =>
      current.save.mutateAsync(
        kind === 'opening'
          ? {
              content: current.form.state.values.content,
              expectedVersion: current.record.version,
              expectedSourceVersion: 'source',
            }
          : current.form.state.values,
      ),
    snapshot: () =>
      kind === 'opening' ? current.form.state.values.content : current.form.state.values,
  };
}

for (const kind of ['opening', 'blueprint'] as const) {
  void test(`${kind}: typing while old queries cancel survives replacement`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    const snapshot = view.snapshot();
    const cancelled = deferred<void>();
    t.mock.method(view.client, 'cancelQueries', () => cancelled.promise);
    let pending!: Promise<void>;
    await view.flush(() => {
      pending = view.editor.replaceFromSavedRecord(view.result, snapshot);
    });
    await view.edit('Typed while cancelling');
    view.refreshed.resolve();
    await view.flush(() => cancelled.resolve());
    await pending;
    assert.equal(view.editor.content.name, 'Typed while cancelling');
    assert.equal(view.editor.dirty, true);
  });

  void test(`${kind}: old Apply cannot regress a newer save accepted during query cancellation`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    const snapshot = view.snapshot();
    const cancelled = deferred<void>();
    let cancellations = 0;
    t.mock.method(view.client, 'cancelQueries', () =>
      ++cancellations === 1 ? cancelled.promise : Promise.resolve(),
    );
    let pending!: Promise<void>;
    await view.flush(() => {
      pending = view.editor.replaceFromSavedRecord(view.result, snapshot);
    });
    await view.edit('Newer saved fields');
    const current =
      kind === 'opening'
        ? { ...view.result, version: 3, draft: { ...view.editor.form.state.values.content } }
        : { ...view.result, version: 3, ...view.editor.form.state.values };
    view.refreshed.resolve();
    view.stored.resolve(current);
    await view.flush(() => view.save());
    assert.equal(view.editor.record.version, 3);
    assert.equal(view.editor.dirty, false);
    await view.edit('Even newer unsaved fields');
    await view.flush(() => cancelled.resolve());
    await pending;
    assert.equal(view.editor.record.version, 3);
    assert.equal(view.editor.content.name, 'Even newer unsaved fields');
    assert.equal(view.editor.dirty, true);
  });

  void test(`${kind}: reload preserves edits made while its response is pending`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    let pending!: Promise<unknown>;
    await view.flush(() => {
      pending = view.editor.reload.mutateAsync();
    });
    await view.edit('Typed during reload');
    await view.flush(() => view.response.resolve(view.result));
    assert.ok(view.invalidation.mock.callCount() > 0);
    assert.equal(view.editor.content.name, 'Typed during reload');
    assert.equal(view.editor.record.version, 2);
    assert.equal(view.editor.dirty, true);
    await view.flush(() => view.refreshed.resolve());
    await pending;
    assert.equal(view.editor.content.name, 'Typed during reload');
  });

  void test(`${kind}: accepted replacement finishes before related refreshes and preserves later typing`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    const snapshot = view.snapshot();
    let pending!: Promise<void>;
    await view.flush(() => {
      pending = view.editor.replaceFromSavedRecord(view.result, snapshot);
    });
    assert.ok(view.invalidation.mock.callCount() > 0);
    assert.equal(view.editor.content.name, 'Reloaded');
    assert.equal(view.editor.dirty, false);
    await view.edit('Typed during history refresh');
    await view.flush(() => view.refreshed.resolve());
    await pending;
    assert.equal(view.editor.content.name, 'Typed during history refresh');
    assert.equal(view.editor.dirty, true);
  });

  void test(`${kind}: Apply acknowledges its saved revision while retaining edits since its request`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    const snapshot = view.snapshot();
    await view.edit('Typed while applying');
    let pending!: Promise<void>;
    await view.flush(() => {
      pending = view.editor.replaceFromSavedRecord(view.result, snapshot);
    });
    await view.flush(() => view.refreshed.resolve());
    await pending;
    assert.equal(view.editor.record.version, 2);
    assert.equal(view.editor.content.name, 'Typed while applying');
    assert.equal(view.editor.dirty, true);
  });
}
