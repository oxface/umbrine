import { Link } from '@tanstack/react-router';
import { PencilIcon, PlusIcon, Trash2Icon, SaveIcon, EyeIcon } from 'lucide-react';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { SavedValue } from '@umbrine/growth-objective-work';
import type { Baseline, Requirement } from './api';
import { SkillMapping, SkillReference } from './SkillMapping';
export function Baselines({
  organizationSlug,
  entries,
  onChange,
  sharedPersonSlug,
}: {
  organizationSlug: string;
  entries: Baseline[];
  sharedPersonSlug?: string;
  onChange?: (entries: Baseline[]) => void;
}) {
  const { t } = useTranslation('roadmap');
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });
  const pageIndex = Math.min(
    pagination.pageIndex,
    Math.max(0, Math.ceil(entries.length / pagination.pageSize) - 1),
  );
  const [editing, setEditing] = useState<Baseline | 'new' | null>(null);
  const columns: ColumnDef<typeof collectionTableFeatures, Baseline>[] = [
    {
      id: 'skill',
      header: t(($) => $.requirements),
      cell: ({ row }) => (
        <SkillReference
          compact
          sharedPersonSlug={sharedPersonSlug}
          organizationSlug={organizationSlug}
          requirement={{ ...row.original, pointKey: null }}
        />
      ),
      enableSorting: false,
    },
    {
      id: 'date',
      header: t(($) => $.baselineDate),
      accessorKey: 'assessedOn',
      enableSorting: false,
    },
    {
      id: 'source',
      header: t(($) => $.baselineSource),
      cell: ({ row }) => (
        <span className="line-clamp-2 max-w-sm whitespace-normal wrap-break-word">
          {row.original.sourceReviewId && !sharedPersonSlug ? (
            <Link
              to="/organizations/$organizationSlug/performance-reviews/$reviewId"
              params={{ organizationSlug, reviewId: row.original.sourceReviewId }}
              className="text-primary underline"
            >
              {row.original.source}
            </Link>
          ) : (
            row.original.source
          )}
        </span>
      ),
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.gapColumn),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {t(($) => (row.original.sourceReviewId ? $.approvedSnapshot : $.provisional))}
        </Badge>
      ),
      enableSorting: false,
    },
    {
      id: 'actions',
      header: t(($) => (onChange ? $.edit : $.viewRequirements)),
      cell: ({ row }) => (
        <Button variant="outline" onClick={() => setEditing(row.original)}>
          {onChange ? <PencilIcon aria-hidden="true" /> : <EyeIcon aria-hidden="true" />}
          {t(($) => (onChange ? $.edit : $.viewRequirements))}
        </Button>
      ),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: entries,
    columns,
    getRowId: (row) => row.skillSlug,
    state: { pagination: { ...pagination, pageIndex } },
    onPaginationChange: setPagination,
  });
  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2>{t(($) => $.baseline)}</h2>
        {onChange && (
          <Button onClick={() => setEditing('new')}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.addBaseline)}
          </Button>
        )}
      </div>
      <p className="text-sm text-muted-foreground">{t(($) => $.baselineHelp)}</p>
      {entries.length ? (
        <div className="overflow-hidden rounded-xl border border-border">
          <CollectionResults
            table={table}
            label={t(($) => $.baseline)}
            identityColumn="skill"
            recordLabel={(row) => row.skillSlug}
          />
          <CollectionPagination
            total={entries.length}
            pageIndex={pageIndex}
            pageSize={pagination.pageSize}
            onPageChange={(index) =>
              setPagination((previous) => ({ ...previous, pageIndex: index }))
            }
            onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
          />
        </div>
      ) : (
        <p className="rounded-xl border border-dashed border-border p-6 text-sm text-muted-foreground">
          {t(($) => $.noBaseline)}
        </p>
      )}
      {editing && (
        <RecordPanel
          title={t(($) =>
            !onChange ? $.baseline : editing === 'new' ? $.addBaseline : $.editBaseline,
          )}
          description={!onChange ? t(($) => $.provisional) : undefined}
          onClose={() => setEditing(null)}
        >
          {onChange ? (
            <BaselineForm
              organizationSlug={organizationSlug}
              initial={editing === 'new' ? undefined : editing}
              onSave={(entry) => {
                onChange([
                  ...entries.filter(
                    (item) =>
                      item.skillSlug !== entry.skillSlug &&
                      (editing === 'new' || item.skillSlug !== editing.skillSlug),
                  ),
                  entry,
                ]);
                setEditing(null);
              }}
            />
          ) : (
            editing !== 'new' && (
              <>
                <SkillReference
                  organizationSlug={organizationSlug}
                  sharedPersonSlug={sharedPersonSlug}
                  requirement={{ ...editing, pointKey: null }}
                  defaultOpen
                />
                <dl className="space-y-4">
                  <SavedValue label={t(($) => $.baselineDate)} value={editing.assessedOn} />
                  <SavedValue label={t(($) => $.baselineSource)} value={editing.source} />
                  <SavedValue label={t(($) => $.baselineNotes)} value={editing.notes} />
                </dl>
              </>
            )
          )}
          {onChange && editing !== 'new' && (
            <Button
              variant="destructive"
              onClick={() => {
                onChange(entries.filter((entry) => entry.skillSlug !== editing.skillSlug));
                setEditing(null);
              }}
            >
              <Trash2Icon aria-hidden="true" />
              {t(($) => $.removeBaseline)}
            </Button>
          )}
        </RecordPanel>
      )}
    </section>
  );
}
function BaselineForm({
  initial,
  organizationSlug,
  onSave,
}: {
  organizationSlug: string;
  onSave: (entry: Baseline) => void;
  initial?: Baseline;
}) {
  const { t } = useTranslation('roadmap');
  const form = useForm({
    defaultValues: {
      reference: initial
        ? ({
            skillSlug: initial.skillSlug,
            revision: initial.revision,
            levelKey: initial.levelKey,
            pointKey: null,
          } as Requirement)
        : (null as Requirement | null),
      assessedOn: initial?.assessedOn ?? '',
      source: initial?.source ?? '',
      notes: initial?.notes ?? '',
    },
    onSubmit: ({ value }) => {
      if (!value.reference || !value.assessedOn || !value.source.trim()) return;
      onSave({
        skillSlug: value.reference.skillSlug,
        revision: value.reference.revision,
        levelKey: value.reference.levelKey,
        assessedOn: value.assessedOn,
        source: value.source,
        notes: value.notes,
      });
      form.reset();
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const dirty = useSelector(form.store, (state) => state.isDirty);
  useUnsavedChanges(dirty);
  return (
    <div className="space-y-4 rounded-xl border border-border p-4">
      <SkillMapping
        organizationSlug={organizationSlug}
        actionLabel={t(($) => $.mapBaseline)}
        onSelect={(reference) => form.setFieldValue('reference', reference)}
      />
      {values.reference && (
        <SkillReference organizationSlug={organizationSlug} requirement={values.reference} />
      )}
      <form
        className="grid gap-4"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <form.Field
          name="assessedOn"
          validators={{ onSubmit: ({ value }) => (!value ? t(($) => $.required) : undefined) }}
        >
          {(field) => <FormTextField field={field} label={t(($) => $.baselineDate)} type="date" />}
        </form.Field>
        <form.Field
          name="source"
          validators={{
            onSubmit: ({ value }) => (!value.trim() ? t(($) => $.required) : undefined),
          }}
        >
          {(field) => <FormTextField field={field} label={t(($) => $.baselineSource)} rows={3} />}
        </form.Field>
        <form.Field name="notes">
          {(field) => <FormTextField field={field} label={t(($) => $.baselineNotes)} rows={3} />}
        </form.Field>
        <p className="text-sm">{t(($) => $.baselineReplace)}</p>
        <Button type="submit" className="justify-self-start" disabled={!values.reference}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $.recordBaseline)}
        </Button>
      </form>
    </div>
  );
}
