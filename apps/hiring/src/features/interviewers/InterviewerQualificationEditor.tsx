import { useId } from 'react';
import { Textarea } from '@umbrine/ui/components/textarea';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Trash2Icon, CheckIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { CriterionPreview } from '../criteria/CriterionPreview';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { CriterionRevisionNotice } from '@/shared/criteria/CriterionRevisionNotice';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { interviewersApi, type Qualification } from './api';
export function InterviewerQualificationEditor({
  organizationSlug,
  qualification,
  disabled,
  onChange,
  onRemove,
}: {
  organizationSlug: string;
  qualification: Qualification;
  disabled: boolean;
  onChange: (value: Qualification) => void;
  onRemove: () => void;
}) {
  const account = useAccount();
  const contextId = useId();
  const { t } = useTranslation('hiring');
  const revisions = useCriterionRevisions(organizationSlug, qualification.criterionSlug);
  const query = useQuery({
    queryKey: [
      'interviewer-qualification-source',
      account.user.id,
      organizationSlug,
      qualification.criterionSlug,
      qualification.revision,
    ],
    queryFn: () =>
      interviewersApi.source(organizationSlug, qualification.criterionSlug, qualification.revision),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section
      className="grid min-w-0 gap-4 rounded-lg border border-border p-4"
      aria-label={t(($) => $['registry.qualification'])}
    >
      <div className="flex items-start justify-between gap-3">
        <div>
          <h3 className="m-0 text-sm font-semibold">
            {query.data?.revision.content.name ?? qualification.criterionSlug}
          </h3>
          <p className="m-0 mt-1 text-xs text-muted-foreground">
            {t(($) => $['revision'], { number: qualification.revision })}
          </p>
        </div>
        <Button
          variant="ghost"
          size="icon"
          disabled={disabled}
          aria-label={t(($) => $['expertise.remove'], {
            name: query.data?.revision.content.name ?? qualification.criterionSlug,
          })}
          onClick={onRemove}
        >
          <Trash2Icon aria-hidden="true" />
        </Button>
      </div>
      <CriterionRevisionNotice
        organizationSlug={organizationSlug}
        selectedRevision={qualification.revision}
        criterion={revisions.query.data}
      />
      <FieldSelect
        label={t(($) => $['types.selectRevision'])}
        value={String(qualification.revision)}
        disabled={disabled || revisions.query.isPending || revisions.query.isError}
        options={
          revisions.options.length
            ? revisions.options
            : [
                {
                  value: String(qualification.revision),
                  label: t(($) => $['revision'], { number: qualification.revision }),
                },
              ]
        }
        onChange={(revision) =>
          onChange({
            ...qualification,
            revision: Number(revision),
            maximumLevelKey: '',
            rubricFingerprint: '',
          })
        }
      />
      <ErrorMessage error={revisions.query.error} />
      <QueryContent state={query} loading={t(($) => $['openingCriteria'])}>
        {(source) => {
          const levels = source.revision.content.levels;
          const stale =
            !!qualification.rubricFingerprint &&
            qualification.rubricFingerprint !== source.rubricFingerprint;
          const confirm = (maximumLevelKey: string) =>
            onChange({
              ...qualification,
              maximumLevelKey,
              rubricFingerprint: source.rubricFingerprint,
            });
          return (
            <div className="grid gap-4">
              <FieldSelect
                label={t(($) => $['registry.maximumLevel'])}
                value={qualification.maximumLevelKey}
                disabled={disabled}
                options={levels.map((level) => ({ value: level.key, label: level.label }))}
                onChange={confirm}
              />
              <p className="m-0 text-xs text-muted-foreground">
                {t(
                  ($) =>
                    $[
                      qualification.maximumLevelKey
                        ? 'registry.maximumHelp'
                        : 'registry.chooseMaximum'
                    ],
                )}
              </p>
              <div className="grid gap-2">
                <label htmlFor={contextId}>{t(($) => $['technology.qualificationContext'])}</label>
                <Textarea
                  id={contextId}
                  rows={3}
                  maxLength={8000}
                  value={qualification.technologyContext ?? ''}
                  disabled={disabled}
                  onChange={(event) =>
                    onChange({ ...qualification, technologyContext: event.currentTarget.value })
                  }
                  aria-describedby={`${contextId}-help`}
                />
                <p id={`${contextId}-help`} className="m-0 text-xs text-muted-foreground">
                  {t(($) => $['technology.qualificationHelp'])}
                </p>
              </div>
              <Collapsible
                key={String(qualification.revision)}
                defaultOpen={stale || !qualification.maximumLevelKey}
              >
                <CollapsibleTrigger render={<Button variant="outline" size="sm" />}>
                  {t(($) => $['registry.reviewRubric'])}
                </CollapsibleTrigger>
                <CollapsibleContent className="pt-4">
                  <CriterionPreview content={source.revision.content} />
                </CollapsibleContent>
              </Collapsible>
              {stale && (
                <div className="grid gap-3">
                  <p role="status" className="m-0 text-sm">
                    {t(($) => $['registry.reviewRequired'])}
                  </p>
                  <Button
                    variant="outline"
                    disabled={
                      disabled ||
                      !levels.some((level) => level.key === qualification.maximumLevelKey)
                    }
                    onClick={() => confirm(qualification.maximumLevelKey)}
                  >
                    <CheckIcon aria-hidden="true" />
                    {t(($) => $['registry.confirm'])}
                  </Button>
                </div>
              )}
              {levels.length === 0 && (
                <p className="m-0 text-sm">{t(($) => $['registry.noLevels'])}</p>
              )}
            </div>
          );
        }}
      </QueryContent>
    </section>
  );
}
