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
import timeReporting from '../../packages/i18n/src/time-reporting.en.ts';

type OvertimeRequest = components['schemas']['ReportedOvertimeRequest'];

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

const request = (overrides: Partial<OvertimeRequest>): OvertimeRequest => ({
  id: 'request-1',
  entryId: 'entry-1',
  personName: 'Riley Employee',
  projectName: 'Atlas',
  articleName: 'Support',
  weekStart: '2026-09-14',
  workDate: '2026-09-14',
  entryHours: 24,
  hours: 3,
  description: null,
  status: 'Pending',
  requestedAt: '2026-09-15T08:00:00Z',
  decidedAt: null,
  decisionReason: null,
  version: 2,
  awaitsApproverReassignment: false,
  ...overrides,
});

async function approvalsScreen(t: TestContext, requests: OvertimeRequest[]) {
  const window = new Window({ url: 'https://projects.example.test' });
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

  const container = window.document.createElement('div');
  window.document.body.append(container);
  const reactRoot = createRoot(container as unknown as HTMLElement);
  const flush = (operation: () => unknown) =>
    act(async () => {
      await operation();
    });
  t.after(async () => {
    await flush(() => reactRoot.unmount());
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });

  const translations = {
    useTranslation: () => ({
      t: (select: (catalog: typeof timeReporting) => string, values?: Record<string, string>) =>
        Object.entries(values ?? {}).reduce(
          (text, [key, value]) => text.replace(`{{${key}}}`, value),
          select(timeReporting),
        ),
    }),
    useLocale: () => 'en',
    formatNumber: (value: number) => String(value),
  };
  const passthrough = ({ children }: { children?: ReactNode }) => children;
  const Button = ({
    children,
    onClick,
    type = 'button',
  }: {
    children: ReactNode;
    onClick?: () => void;
    type?: 'button' | 'submit';
  }) => createElement('button', { type, onClick }, children);
  const Badge = ({ children }: { children: ReactNode }) =>
    createElement('span', { 'data-badge': '' }, children);
  const decisions: unknown[] = [];
  const shared = moduleAt('packages/time-reporting-work/src/OvertimeRequestTable.tsx', {
    '@umbrine/i18n': translations,
    '@umbrine/ui/components/badge': { Badge },
    '@umbrine/ui/components/collection-results': { CollectionResults: () => null },
    '@umbrine/ui/lib/collection-table': { collectionTableFeatures: {} },
    './reporting-dates': { formatWorkDate: (_: string, date: string) => date },
  });
  const OvertimeRequestTable = ({
    requests,
    onOpen,
  }: {
    requests: OvertimeRequest[];
    onOpen: (request: OvertimeRequest) => void;
  }) =>
    createElement(
      'ul',
      null,
      requests.map((item) =>
        createElement(
          'li',
          { key: item.id },
          createElement('button', { type: 'button', onClick: () => onOpen(item) }, item.id),
        ),
      ),
    );
  const approvals = moduleAt('apps/projects/src/features/reviews/ProjectOvertimeApprovals.tsx', {
    '@umbrine/i18n': translations,
    '@umbrine/time-reporting-work': {
      ...shared,
      OvertimeRequestTable,
      formatWorkDate: (_: string, date: string) => date,
      formatReportingMonth: (_: string, month: string) => month,
      useOvertimeApprovals: () => ({ data: requests }),
      useDecideOvertime: () => ({
        isPending: false,
        error: null,
        mutateAsync: async (decision: unknown) => decisions.push(decision),
      }),
    },
    '@umbrine/ui/components/button': { Button },
    '@umbrine/ui/components/card': { Card: passthrough, CardContent: passthrough },
    '@umbrine/ui/components/error-message': { ErrorMessage: () => null },
    '@umbrine/ui/components/form-text-field': {
      FormTextField: ({ label }: { label: string }) =>
        createElement('textarea', { 'aria-label': label }),
    },
    '@umbrine/ui/components/query-content': {
      QueryContent: ({
        state,
        children,
      }: {
        state: { data: OvertimeRequest[] };
        children: (data: OvertimeRequest[]) => ReactNode;
      }) => children(state.data),
    },
    '@umbrine/ui/components/record-panel': {
      RecordPanel: ({ title, children }: { title: string; children: ReactNode }) =>
        createElement('section', { 'aria-label': title }, children),
    },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: () => undefined },
  });
  const ProjectOvertimeApprovals = approvals.ProjectOvertimeApprovals as (props: {
    organizationSlug: string;
    month: string;
  }) => ReactNode;

  await flush(() =>
    reactRoot.render(
      createElement(ProjectOvertimeApprovals, { organizationSlug: 'aster', month: '2026-09-01' }),
    ),
  );

  return {
    isOvertimeDecidable: shared.isOvertimeDecidable as (request: OvertimeRequest) => boolean,
    async open(id: string) {
      const button = [...container.querySelectorAll('li button')].find(
        (item) => item.textContent === id,
      ) as unknown as HTMLButtonElement;
      await flush(() => button.click());
      return container.querySelector('section[aria-label="Overtime request details"]')!;
    },
    decisions,
  };
}

void test('a voided pending overtime request offers no decision to the original approver', async (t) => {
  const voided = request({ id: 'voided', voidedAt: '2026-09-16T09:00:00Z' });
  const live = request({ id: 'live' });
  const screen = await approvalsScreen(t, [live, voided]);

  assert.equal(screen.isOvertimeDecidable(live), true);
  assert.equal(screen.isOvertimeDecidable(voided), false);

  const voidedPanel = await screen.open('voided');
  const voidedText = voidedPanel.textContent ?? '';
  assert.match(voidedText, /Voided/);
  assert.match(voidedText, /It was: Awaiting authorization\./);
  assert.doesNotMatch(voidedText, /Authorize overtime|Refuse overtime/);
  assert.equal(voidedPanel.querySelector('form'), null);

  const livePanel = await screen.open('live');
  assert.match(livePanel.textContent ?? '', /Authorize overtime/);
  assert.notEqual(livePanel.querySelector('form'), null);
  assert.deepEqual(screen.decisions, []);
});

void test('a voided approval keeps its earlier decision as history', async (t) => {
  const screen = await approvalsScreen(t, [
    request({
      id: 'voided-approval',
      status: 'Approved',
      decidedAt: '2026-09-15T12:00:00Z',
      decisionReason: 'Incident covered.',
      voidedAt: '2026-09-16T09:00:00Z',
    }),
  ]);

  const panel = await screen.open('voided-approval');
  const text = panel.textContent ?? '';
  assert.match(text, /Voided/);
  assert.match(text, /It was: Overtime authorized\./);
  assert.match(text, /Incident covered\./);
  assert.equal(panel.querySelector('form'), null);
});
