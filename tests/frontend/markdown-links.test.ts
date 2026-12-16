import assert from 'node:assert/strict';
import test, { type TestContext } from 'node:test';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import { Window } from 'happy-dom';
import ts from 'typescript';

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

const children = ({ children }: { children?: ReactNode }) => children;
const empty = () => null;
const markdownModule = () =>
  moduleAt('../../packages/ui/src/components/markdown.tsx', {
    './table': {
      Table: children,
      TableBody: children,
      TableCell: children,
      TableHead: children,
      TableHeader: children,
      TableRow: children,
    },
    './code-block': { CodeBlock: empty },
  });
const handbook = [
  'Read the [leave guide](https://intranet.example.com/leave) before replying.',
  '',
  'Then visit www.example.org or [run this](javascript:alert(1)).',
].join('\n');

function page(t: TestContext) {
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
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const root = createRoot(container as unknown as HTMLElement);
  t.after(async () => {
    await act(async () => root.unmount());
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  return {
    container,
    render: (element: ReactNode) => act(async () => root.render(element)),
  };
}

void test('customer handbook Markdown keeps navigable links by default', async (t) => {
  const view = page(t);
  const Markdown = markdownModule().Markdown as (props: { children: string }) => ReactNode;
  await view.render(createElement(Markdown, null, handbook));
  const anchors = [...view.container.querySelectorAll('a[href]')].map((anchor) =>
    anchor.getAttribute('href'),
  );
  assert.deepEqual(anchors, ['https://intranet.example.com/leave', 'http://www.example.org', '']);
});

void test('Operator support view shows tenant link destinations as text without navigation', async (t) => {
  const view = page(t);
  const markdown = markdownModule();
  const session = { id: 'support-1', status: 'Approved', reason: 'Leave question' };
  const OperatorSupportView = moduleAt(
    '../../apps/operator/src/features/operations/OperatorSupportView.tsx',
    {
      '@umbrine/i18n': {
        formatDateTime: () => '',
        useLocale: () => 'en',
        useTranslation: () => ({ t: () => 'Label' }),
      },
      '@umbrine/ui/components/badge': { Badge: children },
      '@umbrine/ui/components/button': {
        Button: ({ children, onClick }: { children: ReactNode; onClick?: () => void }) =>
          createElement('button', { onClick }, children),
      },
      '@umbrine/ui/components/collection-pagination': { CollectionPagination: empty },
      '@umbrine/ui/components/error-message': { ErrorMessage: empty },
      '@umbrine/ui/components/markdown': markdown,
      '@umbrine/ui/components/query-content': {
        QueryContent: ({ state, children }: { state: { data: unknown }; children: Function }) =>
          children(state.data),
      },
      '@umbrine/ui/components/record-panel': {
        RecordPanel: ({ children }: { children: ReactNode }) =>
          createElement('section', null, children),
      },
      '@umbrine/ui/components/save-status': { SaveStatus: empty },
      '@umbrine/ui/components/text-field': { TextField: empty },
      '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: () => {} },
      './useOperatorOperations': {
        useOperatorSupport: () => ({
          sessions: { data: { items: [session], totalCount: 1 }, refetch: async () => {} },
          request: { reset: () => {}, isSuccess: false },
          read: {
            mutate: () => {},
            reset: () => {},
            isPending: false,
            error: null,
            data: { title: 'Leave', section: 'People', markdown: handbook },
          },
        }),
      },
    },
  ).OperatorSupportView as (props: { slug: string; visible: boolean }) => ReactNode;
  await view.render(createElement(OperatorSupportView, { slug: 'northwind', visible: true }));
  await act(async () => {
    (view.container.querySelector('li button') as unknown as { click: () => void }).click();
  });

  const content = view.container.querySelector('section')?.textContent ?? '';
  assert.equal(view.container.querySelectorAll('a').length, 0, 'tenant links must not navigate');
  assert.match(content, /leave guide \(https:\/\/intranet\.example\.com\/leave\)/);
  assert.match(content, /www\.example\.org \(http:\/\/www\.example\.org\)/);
  assert.match(content, /run this/);
  assert.doesNotMatch(content, /javascript:/, 'unsafe destinations stay removed');
});
