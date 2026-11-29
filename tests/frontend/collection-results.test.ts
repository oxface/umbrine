import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, type MouseEvent, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import { Window } from 'happy-dom';
import ts from 'typescript';

type RecordItem = { id: string; name: string; detail: string };
type CellContext = { row: { original: RecordItem } };
type TableOptions = {
  features: unknown;
  data: RecordItem[];
  columns: {
    id: string;
    header: string;
    accessorFn?: (record: RecordItem) => string;
    cell?: (context: CellContext) => ReactNode;
    enableSorting: boolean;
  }[];
  getRowId: (record: RecordItem) => string;
};

function moduleAt(path: string, adapters: Record<string, unknown> = {}) {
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

async function screen(t: TestContext, layout: 'desktop' | 'mobile') {
  const window = new Window({ url: 'https://collections.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  for (const [key, value] of Object.entries({
    window,
    document: window.document,
    navigator: window.navigator,
    Element: window.Element,
    IS_REACT_ACT_ENVIRONMENT: true,
  })) {
    originals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }
  const tablePrimitives = moduleAt('../../packages/ui/src/components/table.tsx');
  const CollectionResults = moduleAt('../../packages/ui/src/components/collection-results.tsx', {
    './table': tablePrimitives,
    './button': { Button: () => null },
  }).CollectionResults as (props: Record<string, unknown>) => ReactNode;
  const { collectionTableFeatures } = moduleAt('../../packages/ui/src/lib/collection-table.ts');
  const require = createRequire(
    new URL('../../packages/ui/src/components/collection-results.tsx', import.meta.url),
  );
  const { useTable } = require('@tanstack/react-table') as {
    useTable: (options: TableOptions) => unknown;
  };
  const opened: string[] = [];
  const commands: string[] = [];
  const record = { id: 'one', name: 'First record', detail: 'Record detail' };
  function View() {
    const table = useTable({
      features: collectionTableFeatures,
      data: [record],
      columns: [
        { id: 'name', header: 'Name', accessorFn: (item) => item.name, enableSorting: false },
        {
          id: 'detail',
          header: 'Detail',
          cell: ({ row }) =>
            createElement('span', { 'data-background': true }, row.original.detail),
          enableSorting: false,
        },
        {
          id: 'command',
          header: 'Command',
          cell: ({ row }) =>
            createElement(
              'button',
              {
                type: 'button',
                onClick: () => commands.push(row.original.id),
              },
              createElement('span', { 'data-command': true }, 'Run command'),
            ),
          enableSorting: false,
        },
      ],
      getRowId: (item) => item.id,
    });
    return createElement(CollectionResults, {
      table,
      label: 'Records',
      identityColumn: 'name',
      recordLabel: (item: RecordItem) => item.name,
      recordLink: (item: RecordItem) =>
        createElement('a', {
          href: `/records/${item.id}`,
          onClick: (event: MouseEvent<HTMLAnchorElement>) => {
            event.preventDefault();
            opened.push(item.id);
          },
        }),
    });
  }
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    await flush(() => root.unmount());
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  await flush(() => root.render(createElement(View)));
  const row = container.querySelector(layout === 'desktop' ? 'tbody tr' : 'article');
  assert.ok(row, 'the real collection must render the requested row/card');
  const background = row.querySelector('[data-background]');
  const command = row.querySelector('[data-command]');
  const name = row.querySelector('[data-collection-record-link]');
  assert.ok(background);
  assert.ok(command);
  assert.ok(name);
  return {
    opened,
    commands,
    click: (target: 'command' | 'background' | 'name', init = {}) =>
      flush(() => {
        ({ command, background, name })[target].dispatchEvent(
          new window.MouseEvent('click', { bubbles: true, cancelable: true, button: 0, ...init }),
        );
      }),
    selectText: () => {
      const range = window.document.createRange();
      range.selectNodeContents(background);
      window.getSelection().addRange(range);
      assert.equal(window.getSelection().toString(), record.detail);
    },
    clearSelection: () => window.getSelection().removeAllRanges(),
  };
}

for (const layout of ['desktop', 'mobile'] as const) {
  void test(`${layout}: nested row command runs without opening the record; background opens its name link`, async (t) => {
    const view = await screen(t, layout);
    await view.click('command');
    assert.deepEqual(view.commands, ['one']);
    assert.deepEqual(view.opened, []);
    await view.click('background');
    assert.deepEqual(view.commands, ['one']);
    assert.deepEqual(view.opened, ['one']);
  });

  void test(`${layout}: modified and selected-text background clicks do not open the record`, async (t) => {
    const view = await screen(t, layout);
    for (const modifiers of [
      { ctrlKey: true },
      { metaKey: true },
      { shiftKey: true },
      { altKey: true },
      { button: 1 },
    ])
      await view.click('background', modifiers);
    assert.deepEqual(view.opened, []);
    view.selectText();
    await view.click('background');
    assert.deepEqual(view.opened, []);
    view.clearSelection();
    await view.click('background');
    assert.deepEqual(view.opened, ['one']);
  });

  void test(`${layout}: the record name link invokes its action once`, async (t) => {
    const view = await screen(t, layout);
    await view.click('name');
    assert.deepEqual(view.opened, ['one']);
    assert.deepEqual(view.commands, []);
  });
}
