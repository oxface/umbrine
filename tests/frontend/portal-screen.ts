import assert from 'node:assert/strict';
import type { TestContext } from 'node:test';
import { existsSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { compileFunction } from 'node:vm';
import { createElement, useState, type ReactNode } from 'react';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import ts from 'typescript';

export type Modules = Record<string, unknown>;

const root = new URL('../../', import.meta.url);

function sourcePath(path: string) {
  const extension = ['.ts', '.tsx'].find((item) => existsSync(new URL(path + item, root)));
  return extension && path + extension;
}

/**
 * Mounts portal components with the real shared controls in a browser document. Only the modules in
 * `stubs` (repository paths without extension) replace some of their exports, usually the transport.
 * Translations answer with their key. React schedules its own renders, as in the browser.
 */
export async function portalScreen(t: TestContext, stubs: Modules) {
  const window = new Window({ url: 'https://portal.example.test' });
  const originals = new Map<string, PropertyDescriptor | undefined>();
  const provide = (key: string, value: unknown) => {
    originals.set(key, Object.getOwnPropertyDescriptor(globalThis, key));
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  };
  provide('window', window);
  provide('document', window.document);
  provide('navigator', window.navigator);
  for (const key of Object.getOwnPropertyNames(window))
    if (!(key in globalThis)) provide(key, Reflect.get(window, key));

  const packages: Modules = {
    '@tanstack/react-query': query,
    '@umbrine/auth': {
      useAccount: () => ({ user: { id: 'editor' } }),
      useSession: () => ({ data: { user: { id: 'editor' } } }),
    },
    '@umbrine/i18n': {
      useLocale: () => 'en',
      problemMessage: () => 'problem',
      useTranslation: () => ({
        t: (select: (keys: object) => string) => select(new Proxy({}, { get: (_, key) => key })),
      }),
    },
  };
  // This document has no layout: without a width, a record panel takes itself for a hidden one.
  const measured: Modules = {
    'packages/ui/src/hooks/use-element-width': {
      useElementWidth: () => ({ ref: { current: null }, width: 800 }),
    },
  };
  const loaded = new Map<string, Modules>();
  function load(path: string): Modules {
    const known = loaded.get(path);
    if (known) return known;

    const file = sourcePath(path);
    if (!file) throw new Error(`No source file for ${path}`);
    const source = new URL(file, root);
    const require = createRequire(source);
    const exports: Modules = {};
    loaded.set(path, exports);
    const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
      compilerOptions: {
        module: ts.ModuleKind.CommonJS,
        target: ts.ScriptTarget.ES2022,
        jsx: ts.JsxEmit.ReactJSX,
      },
    }).outputText;
    compileFunction(compiled, ['require', 'exports'])((id: string): unknown => {
      if (id in packages) return packages[id];

      const [, name, entry = 'index'] = /^@umbrine\/([^/]+)(?:\/(.+))?$/.exec(id) ?? [];
      const local = name
        ? `packages/${name}/src/${entry}`
        : id.startsWith('@/')
          ? id.replace('@', path.split('/', 2).join('/') + '/src')
          : id.startsWith('.') && new URL(id, source).href.slice(root.href.length);
      return local && sourcePath(local) ? load(local) : require(id);
    }, exports);
    Object.assign(exports, measured[path], stubs[path]);
    return exports;
  }

  // React asks the document once, when it loads, how it reports input. All test files share one
  // process, so an earlier one may have loaded it without a document.
  const require = createRequire(import.meta.url);
  for (const loadedPath of Object.keys(require.cache))
    if (loadedPath.includes('react-dom-client')) delete require.cache[loadedPath];
  delete require.cache[require.resolve('react-dom/client')];
  const { createRoot } = require('react-dom/client') as typeof import('react-dom/client');
  const client = new query.QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity, staleTime: Infinity } },
  });
  const container = window.document.createElement('div');
  window.document.body.append(container);
  const reactRoot = createRoot(container as unknown as HTMLElement);
  const { UnsavedChangesProvider } = load('packages/ui/src/components/unsaved-changes') as {
    UnsavedChangesProvider: (props: { children?: ReactNode }) => ReactNode;
  };
  const document = window.document as unknown as Document;
  /** Lets React, its effects and the floating controls finish what an event has started. */
  const settle = async () => {
    for (let turn = 0; turn < 5; turn++) await new Promise((resolve) => setTimeout(resolve, 5));
  };
  let show!: (content: ReactNode) => void;
  function Page() {
    const [content, setContent] = useState<ReactNode>(null);
    show = setContent;
    return content;
  }
  t.after(async () => {
    reactRoot.unmount();
    await settle();
    client.clear();
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });

  reactRoot.render(
    createElement(
      query.QueryClientProvider,
      { client },
      createElement(UnsavedChangesProvider, null, createElement(Page)),
    ),
  );
  await settle();
  return {
    client,
    load,
    settle,
    document,
    /** Shows the content, or updates it in place, without touching the providers around it. */
    render: async (content: ReactNode) => {
      show(content);
      await settle();
    },
    field: (label: string) => {
      const labelled = Array.from(document.querySelectorAll('label')).find(
        (element) => element.textContent === label,
      );
      const field = labelled
        ? document.getElementById(labelled.htmlFor)
        : document.querySelector(`[aria-label="${label}"]`);
      assert.ok(field, `Expected a field ${label}`);
      return field as HTMLInputElement;
    },
  };
}

/** Types into a field as the browser does: the native value changes, then React hears the event. */
export function typeInto(field: Element, value: string) {
  const prototype = Object.getPrototypeOf(field) as object;
  Object.getOwnPropertyDescriptor(prototype, 'value')!.set!.call(field, value);
  field.dispatchEvent(new window.Event('input', { bubbles: true }));
}
