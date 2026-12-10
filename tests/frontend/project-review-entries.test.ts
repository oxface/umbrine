import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import test, { type TestContext } from 'node:test';
import { compileFunction } from 'node:vm';
import { act, createElement, type ReactNode } from 'react';
import { createRoot } from 'react-dom/client';
import { Window } from 'happy-dom';
import ts from 'typescript';
import type { components } from '../../packages/api-client/src/generated/api.ts';
import messages from '../../packages/i18n/src/time-reporting.en.ts';

type Version = components['schemas']['TimeEntryVersion'];
type Row = { id: string; version: number; personId: string; status: 'Submitted' };

function reviewScreen(t: TestContext) {
  const window = new Window();
  const globals = Object.entries({
    window,
    document: window.document,
    IS_REACT_ACT_ENVIRONMENT: true,
  });
  const originals = globals.map(
    ([key]) => [key, Object.getOwnPropertyDescriptor(globalThis, key)] as const,
  );
  for (const [key, value] of globals) {
    Object.defineProperty(globalThis, key, { configurable: true, value });
  }

  let entries: Row[] | undefined;
  let approvalPending = false;
  const approvals: Version[][] = [];
  const empty = () => null;
  const content = ({ children }: { children: ReactNode }) => children;
  const adapters: Record<string, unknown> = {
    '@umbrine/time-reporting-work': {
      TimeEntryFilters: empty,
      TimeEntryList: ({
        entries,
        selection,
      }: {
        entries: Row[];
        selection: { ids: Set<string>; toggle: (id: string, checked: boolean) => void };
      }) =>
        entries.map(({ id }) =>
          createElement('input', {
            key: id,
            type: 'checkbox',
            'aria-label': id,
            checked: selection.ids.has(id),
            onChange: () => selection.toggle(id, !selection.ids.has(id)),
          }),
        ),
      TimeEntrySelectionSummary: empty,
      entryStatuses: { submitted: 'Submitted' },
      entryVersion: ({ id, version }: Row) => ({ entryId: id, expectedVersion: version }),
      useApproveTimeEntries: () => ({
        isPending: approvalPending,
        reset: empty,
        mutate: (selection: Version[]) => approvals.push(selection),
      }),
      useTimeEntryFilters: () => ({ result: { data: entries && { entries } } }),
    },
    '@umbrine/app-shell/customer-applications': {},
    '@umbrine/api-client': { ApiError: Error },
    '@umbrine/i18n': {
      useTranslation: () => ({ t: (select: (all: typeof messages) => string) => select(messages) }),
    },
    '@umbrine/ui/components/button': { Button: 'button' },
    '@umbrine/ui/components/card': { Card: content, CardHeader: content, CardContent: content },
    '@umbrine/ui/components/checkbox': {
      Checkbox: ({
        checked,
        onCheckedChange,
      }: {
        checked: boolean;
        onCheckedChange: (value: boolean) => void;
      }) =>
        createElement('input', {
          type: 'checkbox',
          checked,
          onChange: () => onCheckedChange(!checked),
        }),
    },
    '@umbrine/ui/components/collection-toolbar': { CollectionToolbar: content },
    '@umbrine/ui/components/error-message': { ErrorMessage: empty },
    '@umbrine/ui/components/field-select': { FieldSelect: empty },
    '@umbrine/ui/components/query-content': {
      QueryContent: ({ children }: { children: (data: { unfiltered: Row[] }) => ReactNode }) =>
        entries ? children({ unfiltered: entries }) : null,
    },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: empty },
    '../projects/useProjectPermissions': { useProjectPermissions: () => [] },
    './ReviewTimeEntry': { ReviewTimeEntry: empty },
  };
  const source = new URL(
    '../../apps/projects/src/features/reviews/ProjectReviewEntries.tsx',
    import.meta.url,
  );
  const require = createRequire(source);
  const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
    compilerOptions: {
      module: ts.ModuleKind.CommonJS,
      target: ts.ScriptTarget.ES2022,
      jsx: ts.JsxEmit.ReactJSX,
    },
  }).outputText;
  const exports: Record<string, unknown> = {};
  compileFunction(compiled.replaceAll('import.meta.env', 'env'), ['require', 'exports', 'env'])(
    (id: string) => (id in adapters ? adapters[id] : require(id)),
    exports,
    {},
  );
  const ProjectReviewEntries = exports.ProjectReviewEntries as (props: {
    organizationSlug: string;
    reviewerPersonId: string;
    period: { month: string; today: string };
  }) => ReactNode;
  const root = createRoot(window.document.body as unknown as HTMLElement);
  t.after(async () => {
    await act(async () => root.unmount());
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });
  const checkbox = (id: string) => {
    const input = window.document.querySelector(`input[aria-label="${id}"]`);
    assert.ok(input instanceof window.HTMLInputElement);
    return input;
  };
  return {
    approvals,
    refresh: (rows?: Row[], pending = false) =>
      act(async () => {
        entries = rows;
        approvalPending = pending;
        root.render(
          createElement(ProjectReviewEntries, {
            organizationSlug: 'studio',
            reviewerPersonId: 'reviewer',
            period: { month: '2026-11-01', today: '2026-11-30' },
          }),
        );
      }),
    checked: (id: string) => checkbox(id).checked,
    select: (id: string) => act(async () => checkbox(id).click()),
    selectAll: () =>
      act(async () => {
        const input = window.document.querySelector('label input');
        assert.ok(input instanceof window.HTMLInputElement);
        input.click();
      }),
    approve: () =>
      act(async () => {
        const button = window.document.querySelector('button');
        assert.ok(button && !button.disabled);
        button.click();
      }),
    status: () => window.document.querySelector('[role=status]')?.textContent,
  };
}

function row(id: string, version: number): Row {
  return { id, version, personId: 'reporter', status: 'Submitted' };
}

void test('a changed revision is excluded from approval until deliberately reselected', async (t) => {
  const screen = reviewScreen(t);
  const unchanged = row('unchanged', 7);
  await screen.refresh([unchanged, row('revised', 1)]);
  await screen.selectAll();
  assert.ok(screen.checked('revised'));

  await screen.refresh([unchanged, row('revised', 2)]);
  assert.ok(screen.checked('unchanged'));
  assert.equal(screen.checked('revised'), false);
  assert.match(screen.status() ?? '', /select .*again/i);
  await screen.approve();
  assert.deepEqual(screen.approvals, [[{ entryId: 'unchanged', expectedVersion: 7 }]]);

  await screen.select('revised');
  await screen.approve();
  assert.deepEqual(screen.approvals[1], [
    { entryId: 'unchanged', expectedVersion: 7 },
    { entryId: 'revised', expectedVersion: 2 },
  ]);
});

void test('only a successful snapshot drops a missing selection, which stays cleared if it returns', async (t) => {
  const screen = reviewScreen(t);
  const unchanged = row('unchanged', 7);
  const missing = row('missing', 3);
  await screen.refresh([unchanged, missing]);
  await screen.selectAll();

  await screen.refresh();
  await screen.refresh([unchanged, missing]);
  assert.ok(screen.checked('missing'), 'temporary lack of data does not invalidate a selection');

  await screen.refresh([unchanged]);
  assert.match(screen.status() ?? '', /select .*again/i);
  await screen.refresh([unchanged, missing]);
  assert.ok(screen.checked('unchanged'));
  assert.equal(screen.checked('missing'), false);

  await screen.selectAll();
  await screen.approve();
  assert.deepEqual(screen.approvals, [
    [
      { entryId: 'unchanged', expectedVersion: 7 },
      { entryId: 'missing', expectedVersion: 3 },
    ],
  ]);
});

void test('a row missing during a failed approval stays deselected when it returns', async (t) => {
  const screen = reviewScreen(t);
  const unchanged = row('unchanged', 7);
  const missing = row('missing', 3);
  await screen.refresh([unchanged, missing]);
  await screen.selectAll();
  await screen.approve();
  assert.deepEqual(screen.approvals[0], [
    { entryId: 'unchanged', expectedVersion: 7 },
    { entryId: 'missing', expectedVersion: 3 },
  ]);

  // A successful queue refresh omits the row, and another restores it before approval fails.
  await screen.refresh([unchanged], true);
  assert.ok(screen.checked('unchanged'));
  await screen.refresh([unchanged, missing], true);
  await screen.refresh([unchanged, missing]);
  assert.ok(screen.checked('unchanged'));
  assert.equal(screen.checked('missing'), false, 'a missing row must not reselect itself');
  assert.match(screen.status() ?? '', /select .*again/i);

  await screen.approve();
  assert.deepEqual(screen.approvals[1], [{ entryId: 'unchanged', expectedVersion: 7 }]);
  await screen.select('missing');
  await screen.approve();
  assert.deepEqual(screen.approvals[2], [
    { entryId: 'unchanged', expectedVersion: 7 },
    { entryId: 'missing', expectedVersion: 3 },
  ]);
});
