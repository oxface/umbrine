import { useId } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import {
  structureApi,
  type StructureWorkspace,
  type StructureVersion,
  type UnitLeadAssignment,
} from './api';

export type UnitLeadAction =
  | { kind: 'schedule'; version: StructureVersion }
  | { kind: 'end' | 'cancel'; version: StructureVersion; lead: UnitLeadAssignment };

export function UnitLeadEditor({
  action,
  organizationSlug,
  unitId,
  today,
  titles,
  formatDay,
  onSaved,
  onClose,
}: {
  action: UnitLeadAction;
  organizationSlug: string;
  unitId: string;
  today: string;
  titles: string[];
  formatDay: (value: string) => string;
  onSaved: (workspace: StructureWorkspace) => Promise<void>;
  onClose: () => void;
}) {
  const { t } = useTranslation('organization');
  const { user } = useAccount();
  const titleOptions = useId();
  const scheduling = action.kind === 'schedule';
  const candidates = useQuery({
    queryKey: ['unit-lead-candidates', user.id, organizationSlug],
    queryFn: () => structureApi.leadCandidates(organizationSlug),
    enabled: scheduling,
    meta: { errorDisplay: 'inline' },
  });
  const save = useMutation({
    mutationFn: (value: { personId: string; title: string; startsOn: string; endsOn: string }) => {
      if (action.kind === 'schedule')
        return structureApi.scheduleLead(organizationSlug, unitId, {
          ...value,
          title: value.title.trim() || null,
          endsOn: value.endsOn || null,
          expectedVersion: action.version,
        });
      if (action.kind === 'end')
        return structureApi.endLead(organizationSlug, unitId, action.lead.id, {
          endsOn: value.endsOn,
          expectedVersion: action.version,
        });

      return structureApi.cancelLead(organizationSlug, unitId, action.lead.id, action.version);
    },
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { personId: '', title: '', startsOn: today, endsOn: '' },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync(value);
      } catch {
        // Leave the dates and selection available for correction.
      }
    },
  });
  const { isDefaultValue, values } = useSelector(form.store, (state) => state);
  useUnsavedChanges(!isDefaultValue || save.isPending);
  const complete =
    action.kind === 'schedule'
      ? Boolean(values.personId && values.startsOn)
      : action.kind === 'cancel' || Boolean(values.endsOn);
  const people = candidates.data ?? [];
  const occurrences = new Map<string, number>();
  for (const person of people)
    occurrences.set(person.displayName, (occurrences.get(person.displayName) ?? 0) + 1);

  return (
    <form
      className="grid gap-4 rounded-lg border bg-muted/30 p-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (complete && !save.isPending) void form.handleSubmit();
      }}
    >
      {scheduling ? (
        <>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['structure.leadHandover'])}
          </p>
          <form.Field name="personId">
            {(field) => (
              <FieldSelect
                label={t(($) => $['structure.leadPerson'])}
                labelSize="sm"
                value={field.state.value}
                options={people.map((person) => ({
                  value: person.id,
                  label:
                    occurrences.get(person.displayName) === 1
                      ? person.displayName
                      : t(($) => $['structure.leadCandidateWithHandle'], {
                          name: person.displayName,
                          handle: person.slug,
                        }),
                }))}
                onChange={field.handleChange}
                loading={candidates.isPending}
                error={candidates.error}
                onRetry={() => void candidates.refetch()}
                emptyText={t(($) => $['structure.leadCandidatesEmpty'])}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          <form.Field name="title">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['structure.leadTitle'])}
                list={titles.length ? titleOptions : undefined}
                maxLength={100}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          {titles.length > 0 && (
            <datalist id={titleOptions}>
              {titles.map((title) => (
                <option key={title} value={title} />
              ))}
            </datalist>
          )}
        </>
      ) : (
        <p className="m-0 text-sm">
          {action.kind === 'cancel'
            ? t(($) => $['structure.leadCancelDescription'], {
                name: action.lead.personName,
                date: formatDay(action.lead.startsOn),
              })
            : action.lead.personName}
        </p>
      )}
      {action.kind !== 'cancel' && (
        <div className="grid gap-4 sm:grid-cols-2">
          {scheduling && (
            <form.Field name="startsOn">
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $['structure.leadStarts'])}
                  type="date"
                  min={today}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
          )}
          <form.Field name="endsOn">
            {(field) => (
              <FormTextField
                field={field}
                label={t(
                  ($) => $[scheduling ? 'structure.leadEndsOptional' : 'structure.leadEnds'],
                )}
                type="date"
                min={scheduling ? values.startsOn || today : today}
                max={action.kind === 'end' ? (action.lead.endsOn ?? undefined) : undefined}
                disabled={save.isPending}
              />
            )}
          </form.Field>
        </div>
      )}
      <ErrorMessage error={save.error} />
      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          variant={action.kind === 'cancel' ? 'destructive' : 'default'}
          disabled={!complete || save.isPending}
        >
          {t(($) => $[action.kind === 'cancel' ? 'structure.cancelLead' : 'structure.leadSave'])}
        </Button>
        <Button type="button" variant="outline" onClick={onClose} disabled={save.isPending}>
          {t(($) => $['structure.cancel'])}
        </Button>
      </div>
    </form>
  );
}
