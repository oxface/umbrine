import { useEffect, useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { AssistantPanel } from '@umbrine/assistant';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { defaultRevisionNumber } from '@/shared/revisions/defaultRevision';
import { useInterviewContentBatch } from './useInterviewContentBatch';
import { InterviewContentBatchPreview } from './InterviewContentBatchPreview';
import type { Kind } from '../api';

export function InterviewContentBatchAssistant({
  organizationSlug,
  criterionSlug,
}: {
  organizationSlug: string;
  criterionSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const revisions = useCriterionRevisions(organizationSlug, criterionSlug);
  const form = useForm({
    defaultValues: {
      revision: '',
      count: '3',
      kind: 'Question' as Kind,
      notes: '',
      technologyContext: '',
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const settings = {
    revision: Number(values.revision || defaultRevisionNumber(revisions.query.data)),
    kind: values.kind,
    count: Number(values.count),
    notes: values.notes,
    technologyContext: values.technologyContext,
  };
  const assistant = useInterviewContentBatch(organizationSlug, criterionSlug, settings, true);
  const batch = assistant.batch;
  const settingsDirty = useSelector(form.store, (state) => state.isDirty);
  useEffect(() => {
    if (batch && !form.state.isDirty)
      form.reset({
        revision: String(batch.revision),
        count: String(batch.count),
        kind: batch.kind,
        notes: batch.notes,
        technologyContext: batch.technologyContext ?? '',
      });
  }, [batch, form]);
  useUnsavedChanges(
    settingsDirty &&
      (values.notes !== (batch?.notes ?? '') ||
        values.technologyContext !== (batch?.technologyContext ?? '')),
  );

  const reviewed = batch?.status === 'review' ? batch : undefined;
  const [selection, setSelection] = useState<{ version: string; omitted: number[] }>({
    version: '',
    omitted: [],
  });
  const version = batch ? `${batch.id}:${batch.version}` : '';
  const omitted = selection.version === version ? selection.omitted : [];
  const selected =
    batch?.proposal?.items.map((_, index) => index).filter((index) => !omitted.includes(index)) ??
    [];
  return (
    <div className="grid gap-6">
      <div className="grid gap-4 rounded-lg border border-border bg-card p-4">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['content.batchHelp'])}</p>
        <form.Field name="revision">
          {(field) => (
            <FieldSelect
              label={t(($) => $['types.selectRevision'])}
              value={String(
                reviewed?.revision ??
                  (field.state.value || defaultRevisionNumber(revisions.query.data)),
              )}
              options={revisions.options}
              disabled={assistant.pending || !!reviewed}
              onChange={field.handleChange}
            />
          )}
        </form.Field>
        <form.Field name="kind">
          {(field) => (
            <FieldSelect
              label={t(($) => $['content.kind'])}
              value={reviewed?.kind ?? field.state.value}
              options={[
                { value: 'Question', label: t(($) => $['content.kind.Question']) },
                {
                  value: 'PracticalExercise',
                  label: t(($) => $['content.kind.PracticalExercise']),
                },
              ]}
              disabled={assistant.pending || !!reviewed}
              onChange={(kind) => field.handleChange(kind as Kind)}
            />
          )}
        </form.Field>
        <form.Field name="count">
          {(field) => (
            <FieldSelect
              label={t(($) => $['content.batchCount'])}
              value={String(reviewed?.count ?? field.state.value)}
              options={Array.from({ length: 10 }, (_, index) => ({
                value: String(index + 1),
                label: String(index + 1),
              }))}
              disabled={assistant.pending || !!reviewed}
              onChange={field.handleChange}
            />
          )}
        </form.Field>
        <form.Field name="technologyContext">
          {(field) =>
            reviewed ? (
              <p className="m-0 whitespace-pre-wrap text-sm">{reviewed.technologyContext}</p>
            ) : (
              <FormTextField
                field={field}
                label={t(($) => $['technology.context'])}
                description={t(($) => $['technology.contentHelp'])}
                rows={3}
                maxLength={8000}
                disabled={assistant.pending}
              />
            )
          }
        </form.Field>
        <form.Field name="notes">
          {(field) =>
            reviewed ? (
              <p className="m-0 whitespace-pre-wrap text-sm">{reviewed.notes}</p>
            ) : (
              <FormTextField
                field={field}
                label={t(($) => $['context'])}
                description={t(($) => $['contextHelp'])}
                rows={4}
                maxLength={128000}
                disabled={assistant.pending}
              />
            )
          }
        </form.Field>
      </div>
      {batch?.status === 'applied' && (
        <section className="grid gap-3 rounded-lg border border-border bg-card p-4">
          <h2 className="m-0 text-base font-semibold">{t(($) => $['content.createdDrafts'])}</h2>
          {batch.createdDrafts.map((item) => (
            <Link
              key={item.slug}
              to="/organizations/$organizationSlug/interview-content/$itemSlug"
              params={{ organizationSlug, itemSlug: item.slug }}
              className="text-sm text-primary underline"
            >
              {item.name || t(($) => $['content.untitled'])}
            </Link>
          ))}
        </section>
      )}
      <AssistantPanel
        messages={(batch?.messages ?? []).map((message) => ({
          ...message,
          content: message.proposal ? (
            <InterviewContentBatchPreview
              organizationSlug={organizationSlug}
              proposal={message.proposal}
            />
          ) : undefined,
        }))}
        pending={assistant.pending}
        error={assistant.error}
        available={assistant.available}
        reviewing={!!reviewed}
        stale={!!batch?.isStale}
        blocked={!settings.revision}
        applyBlocked={selected.length === 0}
        proposal={
          reviewed?.proposal ? (
            <InterviewContentBatchPreview
              organizationSlug={organizationSlug}
              proposal={reviewed.proposal}
              selected={selected}
              disabled={assistant.pending}
              onToggle={(index, checked) =>
                setSelection({
                  version,
                  omitted: checked ? omitted.filter((item) => item !== index) : [...omitted, index],
                })
              }
            />
          ) : undefined
        }
        onSend={assistant.send}
        onApply={() => assistant.apply(selected)}
        onDiscard={assistant.discard}
        onStartFresh={assistant.startFresh}
      />
    </div>
  );
}
