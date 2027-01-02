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
  sourceVersion: string;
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
  pending: boolean;
  save: { mutateAsync: (request: unknown) => Promise<unknown>; error: Error | null };
  reload: { mutateAsync: () => Promise<unknown> };
  retry: () => void;
  replaceFromSavedRecord: (result: RecordSnapshot, snapshot: unknown) => Promise<void>;
};

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: Error) => void;
  const promise = new Promise<T>((done, fail) => {
    resolve = done;
    reject = fail;
  });
  return { promise, resolve, reject };
}

function loadHook(source: URL, resolve: (id: string) => unknown) {
  const require = createRequire(source);
  const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
  }).outputText;
  const exports: Record<string, (...args: unknown[]) => Editor> = {};
  compileFunction(compiled, ['require', 'exports'])(
    (id: string) => resolve(id) ?? require(id),
    exports,
  );
  return exports;
}

function screen(t: TestContext, kind: 'opening' | 'blueprint', editable = false) {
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
  let accepted = () => {};
  // Both editors refresh related queries once they have accepted a record and before React draws it.
  const invalidation = t.mock.method(client, 'invalidateQueries', () => {
    accepted();
    accepted = () => {};
    return refreshed.promise;
  });
  const blueprintKey = ['opening-blueprint', 'reviewer', 'organization', 'opening'];
  const saveBlueprint = t.mock.fn(
    (_organization: string, _opening: string, _request: unknown) => stored.promise,
  );
  const saveOpening = t.mock.fn(
    (_organization: string, _opening: string, _request: unknown) => stored.promise,
  );
  let guarded = false;
  const useUnsavedChanges = (value: boolean) =>
    useLayoutEffect(() => {
      guarded = value;
    }, [value]);
  const sharedModules = (id: string): unknown => {
    if (id === '@tanstack/react-query') return query;
    if (id === '@umbrine/ui/hooks/use-refresh-phase' || id === './use-refresh-phase')
      return loadHook(
        new URL('../../packages/ui/src/hooks/use-refresh-phase.ts', import.meta.url),
        sharedModules,
      );
    if (id === '@umbrine/ui/components/unsaved-changes') return { useUnsavedChanges };
  };
  const source = new URL(
    kind === 'opening'
      ? '../../apps/hiring/src/features/openings/editor/useOpeningEditor.ts'
      : '../../apps/hiring/src/features/openings/blueprint/useOpeningBlueprintEditor.ts',
    import.meta.url,
  );
  // Run the real editor and shared hook with the same QueryClient context.
  const exports = loadHook(source, (id) => {
    if (id === '@umbrine/ui/hooks/use-record-editor')
      return loadHook(
        new URL('../../packages/ui/src/hooks/use-record-editor.ts', import.meta.url),
        sharedModules,
      );
    if (id === '@umbrine/auth') return { useAccount: () => ({ user: { id: 'reviewer' } }) };
    if (id === '../../workflows/api') return { openingWorkflowKey: () => ['workflow'] };
    if (id === '../api' || id === './api')
      return {
        openingsApi: { get: () => response.promise, saveDraft: saveOpening },
        blueprintApi: { get: () => response.promise, save: saveBlueprint },
      };
    return sharedModules(id);
  });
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
    const blueprint = query.useQuery({
      queryKey: blueprintKey,
      queryFn: () => response.promise,
      initialData: initial,
      enabled: false,
    });
    const value =
      kind === 'opening'
        ? exports.useOpeningEditor('organization', 'opening', initial, editable)
        : exports.useOpeningBlueprintEditor('organization', blueprint.data, editable);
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
    get guarded() {
      return guarded;
    },
    blueprintKey,
    saveBlueprint,
    saves: kind === 'opening' ? saveOpening : saveBlueprint,
    accepted: (version = 2): RecordSnapshot => {
      const values = current.form.state.values;
      return kind === 'opening'
        ? { ...result, version, draft: { ...values.content } }
        : { ...result, version, ...values };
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
    editOnceAccepted: (name: string) => {
      accepted = () => current.form.setFieldValue('content.name', name);
    },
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
    if (kind === 'blueprint')
      assert.deepEqual(view.client.getQueryData(view.blueprintKey), current);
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

  void test(`${kind}: an accepted save stops the warning while refreshes still hold the controls`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('Submitted');
    let pending!: Promise<unknown>;
    await view.flush(() => {
      pending = view.save();
    });
    assert.equal(view.guarded, true);

    await view.flush(() => view.stored.resolve(view.accepted()));
    assert.ok(view.invalidation.mock.callCount() > 0);
    assert.equal(view.editor.dirty, false);
    assert.equal(view.editor.pending, true);
    assert.equal(view.guarded, false);

    await view.edit('Typed during the refreshes');
    assert.equal(view.guarded, true);

    await view.flush(() => view.refreshed.resolve());
    await pending;
    assert.equal(view.editor.pending, false);
    assert.equal(view.editor.content.name, 'Typed during the refreshes');
    assert.equal(view.guarded, true);
  });

  void test(`${kind}: typing during a save keeps the warning through the refreshes`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('Submitted');
    await view.flush(() => void view.save());
    const accepted = view.accepted();
    await view.edit('Typed during the save');
    await view.flush(() => view.stored.resolve(accepted));
    assert.equal(view.editor.pending, true);
    assert.equal(view.editor.dirty, true);
    assert.equal(view.guarded, true);
  });

  void test(`${kind}: an edit changed back during its save keeps the warning`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('Submitted');
    await view.flush(() => void view.save());
    const accepted = view.accepted();
    const cancelled = deferred<void>();
    t.mock.method(view.client, 'cancelQueries', () => cancelled.promise);

    await view.edit('Initial');
    assert.equal(view.editor.dirty, false);
    assert.equal(view.guarded, true);

    // The server has the submitted text before the editor has acknowledged it.
    await view.flush(() => view.stored.resolve(accepted));
    assert.equal(view.editor.dirty, false);
    assert.equal(view.guarded, true);

    await view.flush(() => cancelled.resolve());
    assert.equal(view.editor.content.name, 'Initial');
    assert.equal(view.editor.dirty, true);
    assert.equal(view.guarded, true);
  });

  void test(`${kind}: a failed save keeps the warning`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('Refused');
    const refused = new Error('Refused');
    await view.flush(async () => {
      const saving = view.save();
      view.stored.reject(refused);
      await assert.rejects(saving, refused);
    });
    assert.equal(view.editor.pending, false);
    assert.equal(view.editor.dirty, true);
    assert.equal(view.guarded, true);
  });

  void test(`${kind}: a later save warns while an earlier one still refreshes`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('First');
    await view.flush(() => void view.save());
    await view.flush(() => view.stored.resolve(view.accepted()));
    assert.equal(view.guarded, false);

    await view.edit('Second');
    const second = deferred<RecordSnapshot>();
    view.saves.mock.mockImplementationOnce(() => second.promise);
    await view.flush(() => void view.save());
    const accepted = view.accepted(3);
    await view.edit('First');
    assert.equal(view.editor.dirty, false);
    assert.equal(view.guarded, true);

    await view.flush(() => second.resolve(accepted));
    assert.equal(view.editor.dirty, true);
    assert.equal(view.guarded, true);
  });

  void test(`${kind}: a reload warns during its request and not during the refreshes`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.flush(() => void view.editor.reload.mutateAsync());
    assert.equal(view.editor.dirty, false);
    assert.equal(view.guarded, true);

    await view.flush(() => view.response.resolve(view.result));
    assert.equal(view.editor.content.name, 'Reloaded');
    assert.equal(view.editor.pending, true);
    assert.equal(view.guarded, false);
  });

  for (const { change, accept } of [
    {
      change: 'a save',
      accept: async (view: ReturnType<typeof screen>) => {
        await view.edit('Submitted');
        view.stored.resolve(view.accepted());
        await view.flush(() => view.save());
      },
    },
    {
      change: 'a save that the server changed',
      accept: async (view: ReturnType<typeof screen>) => {
        await view.edit('Submitted');
        view.stored.resolve(view.result);
        await view.flush(() => view.save());
      },
    },
    {
      change: 'a reload',
      accept: async (view: ReturnType<typeof screen>) => {
        view.response.resolve(view.result);
        await view.flush(() => view.editor.reload.mutateAsync());
      },
    },
    {
      change: 'an applied proposal',
      accept: (view: ReturnType<typeof screen>) =>
        view.flush(() => view.editor.replaceFromSavedRecord(view.result, view.snapshot())),
    },
  ]) {
    void test(`${kind}: an edit between accepting ${change} and drawing it stays and is saved next`, async (t) => {
      const view = screen(t, kind, true);
      await view.render();
      view.refreshed.resolve();
      view.editOnceAccepted('Typed before the page was drawn');
      await accept(view);
      assert.equal(view.editor.content.name, 'Typed before the page was drawn');
      assert.equal(view.editor.record.version, 2);
      assert.equal(view.editor.dirty, true);
      assert.equal(view.guarded, true);

      view.saves.mock.resetCalls();
      view.saves.mock.mockImplementation(() => Promise.resolve(view.accepted(3)));
      await view.flush(() => new Promise((resolve) => setTimeout(resolve, 800)));
      assert.equal(view.saves.mock.callCount(), 1);
      const request = view.saves.mock.calls[0]?.arguments[2] as { content: Content };
      assert.equal(request.content.name, 'Typed before the page was drawn');
      assert.equal(view.editor.content.name, 'Typed before the page was drawn');
      assert.equal(view.editor.dirty, false);
      assert.equal(view.guarded, false);
    });
  }

  void test(`${kind}: a save without a newer edit shows the values that the server changed`, async (t) => {
    const view = screen(t, kind);
    await view.render();
    await view.edit('Submitted');
    view.refreshed.resolve();
    view.stored.resolve(view.result);
    await view.flush(() => view.save());
    assert.equal(view.editor.content.name, 'Reloaded');
    assert.equal(view.editor.dirty, false);
  });
}

void test('blueprint: save acknowledges the new revision without replacing later edits', async (t) => {
  const view = screen(t, 'blueprint');
  await view.render();
  await view.edit('Submitted draft');
  let pending!: Promise<unknown>;
  await view.flush(() => {
    pending = view.save();
  });
  assert.equal(view.editor.pending, true);
  assert.equal(view.guarded, true);
  const submitted = view.editor.form.state.values;
  assert.deepEqual(view.saveBlueprint.mock.calls[0]?.arguments, [
    'organization',
    'opening',
    { ...submitted, expectedVersion: 1, expectedSourceVersion: 'source' },
  ]);

  await view.edit('Typed during save');
  const saved = { ...view.result, ...submitted };
  view.refreshed.resolve();
  await view.flush(() => {
    view.stored.resolve(saved);
    return pending;
  });
  assert.deepEqual(view.editor.record, saved);
  assert.deepEqual(view.client.getQueryData(view.blueprintKey), saved);
  assert.deepEqual(view.invalidation.mock.calls[0]?.arguments, [
    {
      queryKey: ['opening-blueprint-history', 'reviewer', 'organization', 'opening'],
    },
  ]);
  assert.equal(view.editor.pending, false);
  assert.equal(view.editor.content.name, 'Typed during save');
  assert.equal(view.editor.dirty, true);
  assert.equal(view.guarded, true);
});

void test('blueprint: retry after Reload sends the current Opening source version and the later edit', async (t) => {
  const view = screen(t, 'blueprint');
  await view.render();
  const initial = view.editor.record;
  await view.edit('Draft against the old source');
  const conflict = new Error('Source changed');
  await view.flush(async () => {
    const saving = view.save();
    view.stored.reject(conflict);
    await assert.rejects(saving, conflict);
  });
  assert.equal(view.editor.save.error, conflict);

  let pending!: Promise<unknown>;
  await view.flush(() => {
    pending = view.editor.reload.mutateAsync();
  });
  assert.equal(view.editor.pending, true);
  await view.edit('Typed during recovery');
  // The Opening source can change without a new blueprint revision.
  const reloaded = { ...initial, sourceVersion: 'current-source' };
  view.refreshed.resolve();
  await view.flush(() => {
    view.response.resolve(reloaded);
    return pending;
  });
  assert.deepEqual(view.client.getQueryData(view.blueprintKey), reloaded);
  assert.equal(view.editor.save.error, null);
  assert.equal(view.editor.content.name, 'Typed during recovery');
  assert.equal(view.guarded, true);

  const values = view.editor.form.state.values;
  view.saveBlueprint.mock.mockImplementationOnce(() =>
    Promise.resolve({ ...reloaded, ...values, version: 2 }),
  );
  await view.flush(() => view.editor.retry());
  assert.deepEqual(view.saveBlueprint.mock.calls[1]?.arguments, [
    'organization',
    'opening',
    { ...values, expectedVersion: 1, expectedSourceVersion: 'current-source' },
  ]);
  assert.equal(view.editor.record.version, 2);
  assert.equal(view.editor.dirty, false);
  assert.equal(view.guarded, false);
});
