import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import { act, createElement, useState, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import ts from 'typescript';
import growth from '../../packages/i18n/src/growth.en.ts';

function moduleAt(path: string, adapters: Record<string, unknown> = {}) {
  const source = new URL(`../../${path}`, import.meta.url);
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

type Requirement = { skillSlug: string; revision: number; levelKey: string };
type Detail = Requirement & { skillName: string; levelLabel: string };

const scope = 'acme';
const resolved: Detail[] = Array.from({ length: 3 }, (_, index) => ({
  skillSlug: `skill-${index}`,
  revision: 1,
  levelKey: 'applied',
  skillName: `Pinned skill ${index}`,
  levelLabel: `Pinned level ${index}`,
}));

async function screen(t: TestContext, initial: Requirement[], labels: Detail[], editable: boolean) {
  const window = new Window({ url: 'https://growth.example.test' });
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
  query.notifyManager.setScheduler(queueMicrotask);
  const client = new query.QueryClient({
    defaultOptions: { queries: { retry: false, gcTime: Infinity } },
  });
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

  const revisionReads: unknown[] = [];
  const api = {
    skillRevision: (...args: unknown[]) => {
      revisionReads.push(args);
      return new Promise(() => {});
    },
  };
  let add: ((requirement: Detail) => void) | undefined;
  const translations = {
    useTranslation: () => ({
      t: (select: (catalog: Record<string, string>) => string) =>
        select(growth as unknown as Record<string, string>),
    }),
  };
  const passthrough = ({ children }: { children?: ReactNode }) => children ?? null;
  const empty = () => null;
  const Button = ({ children, onClick }: { children: ReactNode; onClick?: () => void }) =>
    createElement('button', { onClick }, children);
  const ui = 'packages/ui/src/components/';
  const CollectionResults = moduleAt(ui + 'collection-results.tsx', {
    './button': { Button },
    './table': moduleAt(ui + 'table.tsx'),
  });
  const { ProfileRequirements } = moduleAt(
    'apps/growth/src/features/framework/ProfileRequirements.tsx',
    {
      '@tanstack/react-query': query,
      '@umbrine/auth': { useAccount: () => ({ user: { id: 'maintainer' } }) },
      '@umbrine/i18n': translations,
      '@umbrine/ui/lib/collection-table': moduleAt('packages/ui/src/lib/collection-table.ts'),
      '@umbrine/ui/components/collection-results': CollectionResults,
      '@umbrine/ui/components/record-panel': { RecordPanel: passthrough },
      '@umbrine/ui/components/button': { Button },
      '@umbrine/ui/components/error-message': { ErrorMessage: empty },
      '@umbrine/ui/components/empty': { Empty: passthrough, EmptyTitle: passthrough },
      '@umbrine/ui/components/alert': { Alert: passthrough, AlertDescription: passthrough },
      './api': { api },
      './ProfileRequirementPicker': {
        ProfileRequirementPicker: ({ onAdd }: { onAdd: (requirement: Detail) => void }) => {
          add = onAdd;
          return null;
        },
      },
    },
  ) as {
    ProfileRequirements: (props: {
      organizationSlug: string;
      requirements: Requirement[];
      labels: Detail[];
      editable: boolean;
      onChange: (value: Requirement[]) => void;
    }) => ReactNode;
  };
  const saved: Requirement[][] = [];
  function Harness() {
    const [requirements, setRequirements] = useState(initial);
    return createElement(ProfileRequirements, {
      organizationSlug: scope,
      requirements,
      labels,
      editable,
      onChange: (value) => {
        saved.push(value);
        setRequirements(value);
      },
    });
  }
  await flush(() =>
    root.render(createElement(query.QueryClientProvider, { client }, createElement(Harness))),
  );

  return {
    revisionReads,
    saved,
    get text() {
      return container.textContent ?? '';
    },
    click: (label: string) =>
      flush(() => {
        const control = [...container.querySelectorAll('button')].find(
          (item) => item.textContent?.trim() === label,
        );
        assert.ok(control, `Expected ${label} button`);
        control.click();
      }),
    add: (requirement: Detail) =>
      flush(() => {
        assert.ok(add, 'Expected the requirement picker');
        add(requirement);
      }),
  };
}

void test('profile requirements render server-resolved names and labels without skill revision reads', async (t) => {
  const view = await screen(
    t,
    resolved.map(({ skillSlug, revision, levelKey }) => ({ skillSlug, revision, levelKey })),
    resolved,
    false,
  );

  for (const detail of resolved) {
    assert.ok(view.text.includes(detail.skillName), `Expected ${detail.skillName}`);
    assert.ok(view.text.includes(detail.levelLabel), `Expected ${detail.levelLabel}`);
  }
  assert.equal(view.revisionReads.length, 0, 'labels must come from the profile read');
});

void test('a newly picked requirement shows the picker labels and saves only the label-free reference', async (t) => {
  const view = await screen(t, [], [], true);

  await view.click(growth.addSkillAction);
  await view.add({
    skillSlug: 'go',
    revision: 2,
    levelKey: 'expert',
    skillName: 'Go services',
    levelLabel: 'Expert',
  });

  assert.deepEqual(view.saved.at(-1), [{ skillSlug: 'go', revision: 2, levelKey: 'expert' }]);
  assert.ok(view.text.includes('Go services'));
  assert.ok(view.text.includes('Expert'));
  assert.equal(view.revisionReads.length, 0, 'the picker already loaded the selected revision');
});
