import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { CriterionRevisionNotice } from '@/shared/criteria/CriterionRevisionNotice';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { ChevronDownIcon, Trash2Icon, RotateCcwIcon } from 'lucide-react';
import { CriterionPreview } from '../../criteria/CriterionPreview';
import type { components } from '@umbrine/api-client/schema';
type Requirement = components['schemas']['OpeningRequirementDraft'];
type Source = components['schemas']['OpeningCriterionSource'];
export function OpeningRequirement({
  source,
  value,
  onChange,
  onRemove,
  selectedRevision,
  onRevisionChange,
  onResetRevision,
  disabled,
  organizationSlug,
  canViewSources = true,
}: {
  canViewSources?: boolean;
  source: Source;
  value: Requirement;
  onChange: (value: Requirement) => void;
  onRemove: () => void;
  selectedRevision: number | string;
  onRevisionChange: (revision: number) => void;
  onResetRevision: () => void;
  disabled: boolean;
  organizationSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const revisions = useCriterionRevisions(
    organizationSlug,
    canViewSources ? source.criterionSlug : undefined,
  );
  const knownTarget =
    !value.targetLevelKey ||
    source.content.levels.some((level) => level.key === value.targetLevelKey);
  return (
    <section
      aria-label={source.content.name}
      className="grid gap-4 rounded-lg border border-border p-4"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to={
            source.isPublished
              ? '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber'
              : '/organizations/$organizationSlug/criteria/$criterionSlug'
          }
          params={{
            organizationSlug,
            criterionSlug: source.criterionSlug,
            revisionNumber: String(source.revision),
          }}
          className="font-medium underline underline-offset-4"
        >
          {source.content.name || t(($) => $['untitled'])}
        </Link>
        <Badge variant="secondary">
          {t(($) => $[source.isInherited ? 'openings.inherited' : 'openings.additional'])} ·{' '}
          {t(($) => $[source.isPublished ? 'published' : 'draft'])}
        </Badge>
      </div>
      <p className="m-0 text-xs text-muted-foreground">
        {t(($) => $['revision'], { number: source.revision })}
      </p>
      <CriterionRevisionNotice
        organizationSlug={organizationSlug}
        selectedRevision={selectedRevision}
        criterion={revisions.query.data}
      />
      <FieldSelect
        label={t(($) => $['types.changeRevision'], { name: source.content.name })}
        value={String(selectedRevision)}
        options={
          revisions.options.length
            ? revisions.options
            : [
                {
                  value: String(source.revision),
                  label: t(($) => $['revision'], { number: source.revision }),
                },
              ]
        }
        disabled={
          disabled || !canViewSources || revisions.query.isPending || revisions.query.isError
        }
        onChange={(revision) => onRevisionChange(Number(revision))}
      />
      <ErrorMessage error={revisions.query.error} />
      {source.isInherited && value.revisionOverride != null && (
        <div className="grid gap-2">
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $['openings.revisionOverride'])}
          </p>
          <Button
            variant="outline"
            className="justify-self-start"
            disabled={disabled}
            onClick={onResetRevision}
          >
            <RotateCcwIcon aria-hidden="true" />
            {t(($) => $['openings.resetRevision'])}
          </Button>
        </div>
      )}
      {source.isInherited ? (
        <label className="flex items-center gap-3 text-sm">
          <Checkbox
            disabled={disabled}
            checked={!value.isExcluded}
            onCheckedChange={(included) => onChange({ ...value, isExcluded: !included })}
          />
          {t(($) => $['openings.include'])}
        </label>
      ) : (
        <Button
          variant="ghost"
          size="sm"
          className="justify-self-start"
          disabled={disabled}
          onClick={onRemove}
        >
          <Trash2Icon aria-hidden="true" />
          {t(($) => $['openings.remove'])}
        </Button>
      )}
      <div className="grid gap-4 sm:grid-cols-2">
        <FieldSelect
          label={t(($) => $['openings.target'])}
          value={value.targetLevelKey ?? ''}
          disabled={disabled || value.isExcluded}
          onChange={(target) => onChange({ ...value, targetLevelKey: target || null })}
          options={[
            { value: '', label: t(($) => $['openings.noTarget']) },
            ...(!knownTarget
              ? [{ value: value.targetLevelKey!, label: value.targetLevelKey! }]
              : []),
            ...source.content.levels.map((level) => ({ value: level.key, label: level.label })),
          ]}
        />
        <FieldSelect
          label={t(($) => $['openings.priority'])}
          value={value.priority ?? ''}
          disabled={disabled || value.isExcluded}
          onChange={(priority) =>
            onChange({ ...value, priority: (priority || null) as Requirement['priority'] })
          }
          options={[
            { value: '', label: t(($) => $['openings.unspecified']) },
            ...(['Low', 'Normal', 'High'] as const).map((priority) => ({
              value: priority,
              label: t(($) => $[`openings.priority.${priority}`]),
            })),
          ]}
        />
      </div>
      {!knownTarget && (
        <p role="status" className="m-0 text-sm text-destructive">
          {t(($) => $['openings.invalidTarget'])}
        </p>
      )}
      <TextField
        label={t(($) => $['openings.notes'])}
        rows={3}
        value={value.assessmentNotes}
        disabled={disabled}
        onChange={(assessmentNotes) => onChange({ ...value, assessmentNotes })}
      />
      <Collapsible>
        <CollapsibleTrigger render={<Button variant="ghost" size="sm" />}>
          <ChevronDownIcon aria-hidden="true" />
          {t(($) => $['types.preview'])}
        </CollapsibleTrigger>
        <CollapsibleContent className="pt-3">
          <CriterionPreview content={source.content} />
        </CollapsibleContent>
      </Collapsible>
    </section>
  );
}
