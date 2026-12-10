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
import messages from '../../packages/i18n/src/organization.en.ts';

type Definition = components['schemas']['StructureDefinition'];
type Workspace = components['schemas']['OrganizationStructureWorkspace'];
type Field = { name: string; handleChange: (value: string) => void };
type SaveRequest = {
  id?: string;
  kind: string;
  name: string;
  parentId: string | null;
  expectedVersion: number;
};

const engineering: Definition = {
  id: 'engineering',
  kind: 'Department',
  name: 'Engineering',
  parentId: null,
  archivedAt: null,
};
const delivery: Definition = {
  id: 'delivery',
  kind: 'BusinessUnit',
  name: 'Delivery',
  parentId: null,
  archivedAt: null,
};

function workspace(version: number, definitions: Definition[]): Workspace {
  return { version, definitions, today: '2026-12-10', unitLeads: [] };
}

function structureScreen(t: TestContext, initial: Workspace) {
  const window = new Window({ url: 'https://organization.example.test' });
  const globals = Object.entries({
    window,
    document: window.document,
    IS_REACT_ACT_ENVIRONMENT: true,
  });
  const originals = globals.map(
    ([key]) => [key, Object.getOwnPropertyDescriptor(globalThis, key)] as const,
  );
  for (const [key, value] of globals) {
    Object.defineProperty(globalThis, key, { configurable: true, writable: true, value });
  }

  let current = initial;
  let acceptLead: ((next: Workspace) => Promise<void>) | undefined;
  const fields = new Map<string, Field>();
  const saves: SaveRequest[] = [];
  const empty = () => null;
  const content = ({ children }: { children?: ReactNode }) => children;
  const mutation = (record?: (request: SaveRequest) => void) => ({
    isPending: false,
    error: null,
    reset: () => undefined,
    mutate: () => undefined,
    mutateAsync: async (request: SaveRequest) => record?.(request),
  });
  const save = mutation((request) => saves.push(request));
  const archive = mutation();
  const adapters: Record<string, unknown> = {
    'lucide-react': { FileUpIcon: empty, PlusIcon: empty },
    '@umbrine/i18n': {
      useTranslation: () => ({
        t: (select: (all: typeof messages) => string) => select(messages),
      }),
    },
    '@umbrine/ui/components/alert-dialog': {
      AlertDialog: empty,
      AlertDialogAction: empty,
      AlertDialogCancel: empty,
      AlertDialogContent: empty,
      AlertDialogDescription: empty,
      AlertDialogFooter: empty,
      AlertDialogHeader: empty,
      AlertDialogTitle: empty,
      AlertDialogTrigger: empty,
    },
    '@umbrine/ui/components/button': { Button: 'button' },
    '@umbrine/ui/components/card': { Card: content, CardContent: content },
    '@umbrine/ui/components/collection-toolbar': { CollectionToolbar: content },
    '@umbrine/ui/components/error-message': { ErrorMessage: empty },
    '@umbrine/ui/components/field-select': { FieldSelect: empty },
    '@umbrine/ui/components/form-text-field': {
      // React ignores text input events dispatched in this environment; drive the form field directly.
      FormTextField: ({ field }: { field: Field }) => {
        fields.set(field.name, field);
        return null;
      },
    },
    '@umbrine/ui/components/query-content': {
      QueryContent: ({
        state,
        children,
      }: {
        state: { data: Workspace };
        children: (data: Workspace) => ReactNode;
      }) => children(state.data),
    },
    '@umbrine/ui/components/record-panel': { RecordPanel: content },
    '@umbrine/ui/components/record-tabs': {
      RecordTabs: ({ items }: { items: { value: string; content: ReactNode }[] }) =>
        items.map((item) => createElement('section', { key: item.value }, item.content)),
    },
    '@umbrine/ui/components/save-status': { SaveStatus: empty },
    '@umbrine/ui/components/unsaved-changes': { useUnsavedChanges: empty },
    './api': {
      kindLabels: {
        BusinessUnit: 'structure.businessUnit',
        Department: 'structure.department',
        Location: 'structure.location',
      },
    },
    './OwnershipRetirementReferences': { OwnershipRetirementReferences: empty },
    './StructureDefinitionsTable': {
      StructureDefinitionsTable: ({
        records,
        onOpen,
      }: {
        records: Definition[];
        onOpen?: (definition: Definition) => void;
      }) =>
        records.map((record) =>
          createElement(
            'button',
            {
              key: record.id,
              type: 'button',
              'data-open': record.id,
              onClick: () => onOpen?.(record),
            },
            record.name,
          ),
        ),
    },
    './StructureImportPanel': { StructureImportPanel: empty },
    './StructureTree': { StructureTree: empty },
    './UnitManagementPanel': { UnitManagementPanel: empty },
    './useOrganizationStructure': {
      useOrganizationStructure: () => ({
        query: { data: current },
        save,
        archive,
        accept: async (next: Workspace) => {
          current = next;
        },
      }),
    },
    './UnitLeadPanel': {
      UnitLeadPanel: ({ accept }: { accept: (next: Workspace) => Promise<void> }) => {
        acceptLead = accept;
        return null;
      },
    },
  };
  const moduleAt = (source: URL): Record<string, unknown> => {
    const require = createRequire(source);
    const compiled = ts.transpileModule(readFileSync(source, 'utf8'), {
      compilerOptions: {
        module: ts.ModuleKind.CommonJS,
        target: ts.ScriptTarget.ES2022,
        jsx: ts.JsxEmit.ReactJSX,
      },
    }).outputText;
    const exports: Record<string, unknown> = {};
    compileFunction(compiled, ['require', 'exports'])((id: string) => {
      if (id in adapters) return adapters[id];
      if (id === './StructureEditor') return moduleAt(new URL('./StructureEditor.tsx', source));
      return require(id);
    }, exports);
    return exports;
  };
  const { OrganizationStructurePanel } = moduleAt(
    new URL(
      '../../apps/organization/src/features/organizations/structure/OrganizationStructurePanel.tsx',
      import.meta.url,
    ),
  ) as { OrganizationStructurePanel: (props: Record<string, unknown>) => ReactNode };

  const root = createRoot(window.document.body as unknown as HTMLElement);
  const render = () =>
    root.render(
      createElement(OrganizationStructurePanel, {
        organizationSlug: 'studio',
        canManage: true,
        canAssignLeads: true,
        canViewPeople: false,
      }),
    );
  t.after(async () => {
    await act(async () => root.unmount());
    await window.happyDOM.close();
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else Reflect.deleteProperty(globalThis, key);
    }
  });

  return {
    saves,
    render: () => act(async () => render()),
    // A successful workspace refresh, for example after a colleague saved.
    refresh: (next: Workspace) =>
      act(async () => {
        current = next;
        render();
      }),
    open: (id: string) =>
      act(async () => {
        const button = window.document.querySelector(`button[data-open="${id}"]`);
        assert.ok(button instanceof window.HTMLButtonElement);
        button.click();
      }),
    rename: (name: string) =>
      act(async () => {
        const field = fields.get('name');
        assert.ok(field);
        field.handleChange(name);
      }),
    // The open editor's unit-lead tab reports an accepted lead change.
    leadChanged: (next: Workspace) =>
      act(async () => {
        assert.ok(acceptLead);
        await acceptLead(next);
        render();
      }),
    save: () =>
      act(async () => {
        const form = window.document.querySelector('form');
        assert.ok(form);
        form.dispatchEvent(new window.Event('submit', { bubbles: true, cancelable: true }));
      }),
  };
}

void test('a lead change keeps a stale general draft on the version it was opened against', async (t) => {
  const screen = structureScreen(t, workspace(1, [delivery, engineering]));
  await screen.render();
  await screen.open('engineering');
  await screen.rename('Platform Engineering');

  // A colleague moves Engineering under Delivery, and the lead tab then acts on that workspace.
  const moved = { ...engineering, parentId: delivery.id };
  await screen.refresh(workspace(2, [delivery, moved]));
  await screen.leadChanged(workspace(3, [delivery, moved]));
  await screen.save();

  // The stale parent must not be paired with the newer version, so the server refuses the save.
  assert.deepEqual(screen.saves, [
    {
      id: 'engineering',
      kind: 'Department',
      name: 'Platform Engineering',
      parentId: null,
      expectedVersion: 1,
    },
  ]);
});

void test('a lead change lets an unchanged general draft save against the new version', async (t) => {
  const screen = structureScreen(t, workspace(1, [delivery, engineering]));
  await screen.render();
  await screen.open('engineering');
  await screen.rename('Platform Engineering');

  await screen.leadChanged(workspace(2, [delivery, engineering]));
  await screen.save();

  assert.deepEqual(screen.saves, [
    {
      id: 'engineering',
      kind: 'Department',
      name: 'Platform Engineering',
      parentId: null,
      expectedVersion: 2,
    },
  ]);
});

void test('a lead change after an unrelated colleague edit keeps the draft saveable', async (t) => {
  const screen = structureScreen(t, workspace(1, [delivery, engineering]));
  await screen.render();
  await screen.open('engineering');
  await screen.rename('Platform Engineering');

  const renamed = { ...delivery, name: 'Client Delivery' };
  await screen.refresh(workspace(2, [renamed, engineering]));
  await screen.leadChanged(workspace(3, [renamed, engineering]));
  await screen.save();

  // The draft only writes Engineering, whose name and parent still match the opened baseline.
  assert.deepEqual(screen.saves, [
    {
      id: 'engineering',
      kind: 'Department',
      name: 'Platform Engineering',
      parentId: null,
      expectedVersion: 3,
    },
  ]);
});
