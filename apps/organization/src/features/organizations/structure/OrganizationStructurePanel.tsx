import { useState } from 'react';
import { FileUpIcon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  kindLabels,
  type StructureDefinition,
  type StructureDefinitionKind,
  type StructureVersion,
  type StructureWorkspace,
} from './api';
import { StructureDefinitionsTable } from './StructureDefinitionsTable';
import { StructureEditor } from './StructureEditor';
import { StructureImportPanel } from './StructureImportPanel';
import { StructureTree } from './StructureTree';
import { UnitManagementPanel } from './UnitManagementPanel';
import { UnitLeadPanel } from './UnitLeadPanel';
import { useOrganizationStructure } from './useOrganizationStructure';

type Editor = {
  definition?: StructureDefinition;
  kind: StructureDefinitionKind;
  version: StructureVersion;
};

// The general draft's version must describe the definition it was opened against. A lead change
// may advance it only while that unit is unchanged; otherwise the opened version stays, so the
// server refuses a save that would overwrite a colleague's name or parent change.
function afterLeadChange(editor: Editor, next: StructureWorkspace): Editor {
  const opened = editor.definition;
  const current = next.definitions.find((row) => row.id === opened?.id);
  const unchanged =
    opened &&
    current &&
    current.kind === opened.kind &&
    current.name === opened.name &&
    current.parentId === opened.parentId &&
    current.archivedAt === opened.archivedAt;

  return unchanged ? { ...editor, version: next.version } : editor;
}

export function OrganizationStructurePanel({
  organizationSlug,
  canManage,
  canAssignLeads,
  canViewPeople,
}: {
  organizationSlug: string;
  canManage: boolean;
  canAssignLeads: boolean;
  canViewPeople: boolean;
}) {
  const { t } = useTranslation('organization');
  const state = useOrganizationStructure(organizationSlug);

  return (
    <QueryContent state={state.query} loading={t(($) => $['structure.loading'])}>
      {(workspace) => (
        <RecordTabs
          label={t(($) => $['structure.title'])}
          items={(['units', 'tree', 'locations'] as const).map((mode) => ({
            value: mode,
            label: t(($) => $[`structure.${mode}`]),
            content: (
              <StructureCollection
                key={mode}
                mode={mode}
                organizationSlug={organizationSlug}
                workspace={workspace}
                state={state}
                canManage={canManage}
                canAssignLeads={canAssignLeads}
                canViewPeople={canViewPeople}
              />
            ),
          }))}
        />
      )}
    </QueryContent>
  );
}

function StructureCollection({
  workspace,
  state,
  organizationSlug,
  canManage,
  canAssignLeads,
  canViewPeople,
  mode,
}: {
  workspace: NonNullable<ReturnType<typeof useOrganizationStructure>['query']['data']>;
  state: ReturnType<typeof useOrganizationStructure>;
  organizationSlug: string;
  canManage: boolean;
  canAssignLeads: boolean;
  canViewPeople: boolean;
  mode: 'units' | 'tree' | 'locations';
}) {
  const { t } = useTranslation('organization');
  const [status, setStatus] = useState('all');
  const [editor, setEditor] = useState<Editor>();
  const [importOpen, setImportOpen] = useState(false);
  const [saved, setSaved] = useState(false);
  const locations = mode === 'locations';
  const tree = mode === 'tree';
  const records = workspace.definitions
    .filter((row) => (row.kind === 'Location') === locations)
    .filter((row) => status === 'all' || Boolean(row.archivedAt) === (status === 'archived'));
  const parentLabels = new Map(
    workspace.definitions.map((row) => [
      row.id,
      t(($) => $['structure.parentOption'], {
        name: row.name,
        kind: t(($) => $[kindLabels[row.kind]]),
      }),
    ]),
  );
  function open(next: Omit<Editor, 'version'>) {
    state.save.reset();
    state.archive.reset();
    setSaved(false);
    setEditor({ ...next, version: workspace.version });
  }
  const openDefinition = (definition: StructureDefinition) =>
    open({ definition, kind: definition.kind });
  const definition = workspace.definitions.find((row) => row.id === editor?.definition?.id);

  return (
    <Card size="sm">
      <CardContent className="grid gap-3">
        {(!tree || canManage) && (
          <CollectionToolbar className="items-end justify-between">
            {!tree && (
              <FieldSelect
                label={t(($) => $['structure.status'])}
                labelSize="sm"
                options={[
                  { value: 'all', label: t(($) => $['structure.allStatuses']) },
                  { value: 'active', label: t(($) => $['structure.active']) },
                  { value: 'archived', label: t(($) => $['structure.archived']) },
                ]}
                value={status}
                onChange={setStatus}
              />
            )}
            {canManage && (
              <div className="ms-auto flex flex-wrap gap-2">
                <Button variant="outline" onClick={() => setImportOpen(true)}>
                  <FileUpIcon aria-hidden="true" />
                  {t(($) => $['structure.importCsv'])}
                </Button>
                <Button onClick={() => open({ kind: locations ? 'Location' : 'Department' })}>
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $[locations ? 'structure.addLocation' : 'structure.addUnit'])}
                </Button>
              </div>
            )}
          </CollectionToolbar>
        )}
        {saved && <SaveStatus state="saved" label={t(($) => $['structure.saved'])} />}
        {tree ? (
          <StructureTree workspace={workspace} onOpen={openDefinition} />
        ) : records.length > 0 ? (
          <StructureDefinitionsTable
            records={records}
            parentLabels={parentLabels}
            locations={locations}
            onOpen={canManage || !locations ? openDefinition : undefined}
          />
        ) : (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $['structure.empty'])}</p>
        )}
        {importOpen && canManage && (
          <StructureImportPanel
            organizationSlug={organizationSlug}
            onClose={() => setImportOpen(false)}
          />
        )}
        {editor && (canManage || editor.definition) && (
          <StructureEditor
            definition={editor.definition}
            definitions={workspace.definitions}
            parentLabels={parentLabels}
            initialVersion={editor.version}
            kind={editor.kind}
            save={state.save}
            archive={state.archive}
            canManage={canManage}
            initialTab={tree ? 'leads' : 'general'}
            unitPeople={
              definition &&
              !locations &&
              canViewPeople && (
                <UnitManagementPanel organizationSlug={organizationSlug} unitId={definition.id} />
              )
            }
            leadDetails={
              definition &&
              !locations && (
                <UnitLeadPanel
                  organizationSlug={organizationSlug}
                  unit={definition}
                  workspace={workspace}
                  canAssign={canAssignLeads}
                  accept={async (next) => {
                    await state.accept(next);
                    setEditor((current) => current && afterLeadChange(current, next));
                  }}
                />
              )
            }
            onClose={() => setEditor(undefined)}
            onSaved={() => {
              setSaved(true);
              setEditor(undefined);
            }}
          />
        )}
      </CardContent>
    </Card>
  );
}
