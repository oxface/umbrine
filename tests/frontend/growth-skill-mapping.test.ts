import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import * as query from '@tanstack/react-query';
import { Window } from 'happy-dom';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import ts from 'typescript';
import roadmap from '../../packages/i18n/src/roadmap.en.ts';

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

type Field = {
  loading: boolean;
  options: { value: string; label: string }[];
  onSearch: (search: string) => void;
  onChange: (value: string) => void;
};

async function screen(t: TestContext, skills: { slug: string; name: string; revision: number }[]) {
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
  // The test decides when the 200 ms search delay elapses, so a slow machine cannot end it early.
  const delays = new Map<number, () => void>();
  let lastDelay = 0;
  Object.assign(window, {
    setTimeout: (callback: () => void, delay: number) => {
      assert.equal(delay, 200, 'only the search delay uses a window timer');
      delays.set(++lastDelay, callback);
      return lastDelay;
    },
    clearTimeout: (id: number) => delays.delete(id),
  });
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

  const searches: string[] = [];
  const adapters = {
    '@tanstack/react-query': query,
    '@umbrine/auth': { useAccount: () => ({ user: { id: 'planner' } }) },
    './api': {
      roadmapApi: {
        skills: async (_organizationSlug: string, search: string) => {
          searches.push(search);
          return { items: skills, pageIndex: 0, pageSize: 25, totalCount: skills.length };
        },
        skillRevisions: async () => [1],
        skill: async () => ({ content: { levels: [] } }),
      },
    },
  };
  const options = moduleAt('apps/growth/src/features/roadmap/useRoadmapOptions.ts', {
    ...adapters,
    '@umbrine/ui/hooks/use-debounced-value': moduleAt(
      'packages/ui/src/hooks/use-debounced-value.ts',
    ),
  });
  const empty = () => null;
  const fields: Record<string, Field> = {};
  const SkillMapping = moduleAt('apps/growth/src/features/roadmap/SkillMapping.tsx', {
    ...adapters,
    './useRoadmapOptions': options,
    '@umbrine/i18n': {
      useTranslation: () => ({
        t: (select: (catalog: typeof roadmap) => string) => select(roadmap),
      }),
    },
    '@umbrine/ui/components/button': { Button: empty },
    '@umbrine/ui/components/error-message': { ErrorMessage: empty },
    '@umbrine/ui/components/field-select': {
      FieldSelect: (props: Field & { label: string }) => {
        fields[props.label] = props;
        return null;
      },
    },
    '../experience/ExperienceGap': { ExperienceGap: empty },
    './GapIndicator': { GapIndicator: empty },
    './planning-gap': {},
    '../mentoring/api': {},
    '../objective-reviews/api': {},
    '@umbrine/growth-objective-work': {},
  }).SkillMapping as (props: {
    organizationSlug: string;
    actionLabel: string;
    onSelect: () => void;
  }) => ReactNode;
  await flush(() =>
    root.render(
      createElement(
        query.QueryClientProvider,
        { client },
        createElement(SkillMapping, {
          organizationSlug: 'assigned-workspace',
          actionLabel: 'Add level',
          onSelect: empty,
        }),
      ),
    ),
  );

  const field = () => fields[roadmap.selectSkill];
  const settle = async () => {
    const deadline = Date.now() + 5000;
    do {
      await flush(() => new Promise((resolve) => setTimeout(resolve, 10)));
      assert.ok(Date.now() < deadline, 'skill options did not finish loading');
    } while (field().loading);
  };
  await settle();
  const elapseDelay = () =>
    flush(() => {
      const due = [...delays.values()];
      delays.clear();
      for (const callback of due) callback();
    });
  return {
    field,
    flush,
    settle,
    elapseDelay,
    searches,
    get text() {
      return container.textContent;
    },
  };
}

void test('choosing a searched skill does not report missing definitions', async (t) => {
  const view = await screen(t, [{ slug: 'rollback', name: 'Deployment rollback', revision: 1 }]);

  await view.flush(() => view.field().onSearch('Deployment'));
  await view.elapseDelay();
  await view.settle();
  assert.equal(view.searches.at(-1), 'Deployment');

  // The real field clears its search in the same update, before the delayed search follows.
  await view.flush(() => {
    view.field().onChange('rollback');
    view.field().onSearch('');
  });
  assert.equal(view.field().loading, true, 'check while the delayed search is still behind');
  assert.ok(!view.text.includes(roadmap.noDefinitions));

  await view.elapseDelay();
  await view.settle();
  assert.ok(!view.text.includes(roadmap.noDefinitions));
});

void test('an empty skill catalog reports missing definitions', async (t) => {
  const view = await screen(t, []);
  assert.ok(view.text.includes(roadmap.noDefinitions));

  await view.flush(() => view.field().onSearch('Deployment'));
  await view.elapseDelay();
  await view.settle();
  await view.flush(() => view.field().onSearch(''));
  await view.elapseDelay();
  await view.settle();
  assert.ok(view.text.includes(roadmap.noDefinitions), 'the message returns after a search');
});
