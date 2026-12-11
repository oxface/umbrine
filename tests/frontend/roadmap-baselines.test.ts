import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import { Window } from 'happy-dom';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import ts from 'typescript';
import type { components } from '../../packages/api-client/src/generated/api.ts';
import messages from '../../packages/i18n/src/roadmap.en.ts';

type Baseline = components['schemas']['RoadmapBaseline'];
type Column = { id: string; cell?: (context: { row: { original: Baseline } }) => ReactNode };

const approved: Baseline = {
  skillSlug: 'rollback',
  revision: 1,
  levelKey: 'basic',
  assessedOn: '2026-03-01',
  source: 'Signed off by the CTO',
  notes: 'Copied from approved standing when this roadmap was created.',
  sourceReviewId: '0193b1f2-0000-7000-8000-000000000001',
};
const provisional: Baseline = {
  skillSlug: 'deploy',
  revision: 2,
  levelKey: 'advanced',
  assessedOn: '2025-11-15',
  source: 'Previous review',
  notes: 'Individual findings were not recorded.',
  sourceReviewId: null,
};
const attribution = 'Approved performance review · 2026-03-01';

function baselinesScreen(
  t: TestContext,
  props: { sharedPersonSlug?: string; onChange?: (entries: Baseline[]) => void },
) {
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

  const empty = () => null;
  const passthrough = ({ children }: { children?: ReactNode }) => children;
  const translate = (
    select: (catalog: typeof messages) => string,
    values: Record<string, string> = {},
  ) => select(messages).replace(/\{\{(\w+)\}\}/g, (_, key: string) => values[key] ?? '');
  // Cells render through the component's own column definitions; table mechanics are not under test.
  const adapters: Record<string, unknown> = {
    '@tanstack/react-router': {
      Link: ({ children, params }: { children: ReactNode; params: { reviewId: string } }) =>
        createElement('a', { href: `/performance-reviews/${params.reviewId}` }, children),
    },
    'lucide-react': new Proxy({}, { get: () => empty }),
    '@umbrine/ui/components/collection-pagination': { CollectionPagination: empty },
    '@umbrine/i18n': { useTranslation: () => ({ t: translate }) },
    '@umbrine/ui/components/button': {
      Button: ({ children, onClick }: { children: ReactNode; onClick?: () => void }) =>
        createElement('button', { type: 'button', onClick }, children),
    },
    '@umbrine/ui/components/form-text-field': {
      FormTextField: ({ field, label }: { field: { state: { value: string } }; label: string }) =>
        createElement('input', { 'aria-label': label, value: field.state.value, readOnly: true }),
    },
    '@tanstack/react-table': {
      useTable: (options: { data: Baseline[]; columns: Column[] }) => options,
    },
    '@umbrine/ui/components/record-panel': {
      RecordPanel: ({
        description,
        children,
        onClose,
      }: {
        description?: string;
        children: ReactNode;
        onClose: () => void;
      }) =>
        createElement(
          'section',
          { role: 'dialog' },
          createElement('p', null, description),
          children,
          createElement('button', { type: 'button', 'data-close': '', onClick: onClose }),
        ),
    },
    '@umbrine/ui/components/badge': { Badge: passthrough },
    '@umbrine/ui/components/collection-results': {
      CollectionResults: ({ table }: { table: { data: Baseline[]; columns: Column[] } }) =>
        table.data.map((original) =>
          createElement(
            'div',
            { key: original.skillSlug, 'data-row': original.skillSlug },
            table.columns.map((column) =>
              createElement(
                'span',
                { key: column.id, 'data-column': column.id },
                column.cell?.({ row: { original } }),
              ),
            ),
          ),
        ),
    },
    '@umbrine/ui/lib/collection-table': { collectionTableFeatures: {} },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: empty },
    '@umbrine/growth-objective-work': {
      SavedValue: ({ label, value }: { label: string; value?: string | null }) =>
        createElement('div', { 'data-label': label }, value),
    },
    './SkillMapping': { SkillMapping: empty, SkillReference: empty },
  };
  const source = new URL('../../apps/growth/src/features/roadmap/Baselines.tsx', import.meta.url);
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
  const Baselines = exports.Baselines as (props: Record<string, unknown>) => ReactNode;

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

  const cell = (skillSlug: string, column: string) =>
    container.querySelector(`[data-row="${skillSlug}"] [data-column="${column}"]`);
  const click = (selector: string) =>
    act(async () => {
      const button = container.querySelector(selector);
      assert.ok(button instanceof window.HTMLButtonElement);
      button.click();
    });
  const panel = () => {
    const dialog = container.querySelector('[role=dialog]');
    assert.ok(dialog);
    return {
      text: dialog.textContent,
      saved: (label: string) => dialog.querySelector(`[data-label="${label}"]`)?.textContent,
      field: (label: string) => {
        const input = dialog.querySelector(`input[aria-label="${label}"]`);
        assert.ok(input instanceof window.HTMLInputElement);
        return input.value;
      },
    };
  };
  return {
    render: () =>
      act(async () =>
        root.render(
          createElement(Baselines, {
            organizationSlug: 'studio',
            entries: [approved, provisional],
            ...props,
          }),
        ),
      ),
    text: () => container.textContent,
    cell,
    open: (skillSlug: string) => click(`[data-row="${skillSlug}"] [data-column="actions"] button`),
    close: () => click('[role=dialog] [data-close]'),
    panel,
  };
}

void test('the owner view shows fixed approved attribution with a review link instead of stored source text', async (t) => {
  const screen = baselinesScreen(t, { onChange: () => undefined });
  await screen.render();

  const source = screen.cell(approved.skillSlug, 'source');
  assert.equal(source?.textContent, attribution);
  assert.equal(
    source?.querySelector('a')?.getAttribute('href'),
    `/performance-reviews/${approved.sourceReviewId}`,
  );
  assert.equal(screen.text().includes(approved.source), false);
  assert.equal(
    screen.cell(provisional.skillSlug, 'source')?.textContent,
    'Self-reported: Previous review',
  );
  assert.equal(screen.cell(approved.skillSlug, 'status')?.textContent, messages.approvedSnapshot);
  assert.equal(screen.cell(provisional.skillSlug, 'status')?.textContent, messages.provisional);
});

void test('the shared view and read panel show approved attribution as plain text', async (t) => {
  const screen = baselinesScreen(t, { sharedPersonSlug: 'employee' });
  await screen.render();

  const source = screen.cell(approved.skillSlug, 'source');
  assert.equal(source?.textContent, attribution);
  assert.equal(source?.querySelector('a'), null);

  await screen.open(approved.skillSlug);
  const panel = screen.panel();
  assert.ok(panel.text.includes(messages.approvedSnapshot));
  assert.equal(panel.text.includes(messages.provisional), false);
  assert.equal(panel.saved(messages.baselineSource), attribution);
  assert.equal(panel.text.includes(approved.source), false);

  await screen.close();
  await screen.open(provisional.skillSlug);
  const provisionalPanel = screen.panel();
  assert.ok(provisionalPanel.text.includes(messages.provisional));
  assert.equal(provisionalPanel.saved(messages.selfReportedSource), provisional.source);
});

void test('replacing an approved level starts a self-reported entry without the approved text', async (t) => {
  const screen = baselinesScreen(t, { onChange: () => undefined });
  await screen.render();

  await screen.open(approved.skillSlug);
  const panel = screen.panel();
  // The approval date belongs to the approved copy; a self-reported replacement states its own.
  assert.equal(panel.field(messages.baselineDate), '');
  assert.equal(panel.field(messages.baselineSource), '');
  assert.equal(panel.field(messages.baselineNotes), '');
  assert.ok(panel.text.includes(messages.baselineReplaceApproved));

  await screen.close();
  await screen.open(provisional.skillSlug);
  const provisionalPanel = screen.panel();
  assert.equal(provisionalPanel.field(messages.baselineDate), provisional.assessedOn);
  assert.equal(provisionalPanel.field(messages.baselineSource), provisional.source);
  assert.ok(provisionalPanel.text.includes(messages.baselineReplace));
});
