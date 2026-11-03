import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { Trash2Icon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { api as criteriaApi } from '@/features/criteria/api';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { CriterionRevisionNotice } from '@/shared/criteria/CriterionRevisionNotice';
import type { Draft } from '../api';
type Reference = Draft['criteria'][number];
export function InterviewContentCriterion({
  organizationSlug,
  reference,
  disabled,
  onChange,
  onRemove,
}: {
  organizationSlug: string;
  reference: Reference;
  disabled: boolean;
  onChange?: (value: Reference) => void;
  onRemove?: () => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const revisions = useCriterionRevisions(organizationSlug, reference.criterionSlug);
  const query = useQuery({
    queryKey: [
      'criterion-revision',
      account.user.id,
      organizationSlug,
      reference.criterionSlug,
      String(reference.revision),
    ],
    queryFn: () =>
      criteriaApi.getRevision(
        organizationSlug,
        reference.criterionSlug,
        Number(reference.revision),
      ),
    refetchInterval: (query) => (query.state.data?.isPublished ? false : 10000),
    meta: { errorDisplay: 'inline' },
  });
  const levels = query.data?.content.levels ?? [];
  const availableLevels = levels.filter(
    (level) => !reference.levelGuidance.some((guidance) => guidance.levelKey === level.key),
  );
  const updateGuidance = (index: number, patch: Partial<Reference['levelGuidance'][number]>) =>
    onChange?.({
      ...reference,
      levelGuidance: reference.levelGuidance.map((guidance, position) =>
        position === index ? { ...guidance, ...patch } : guidance,
      ),
    });
  return (
    <section
      className="grid min-w-0 gap-4 rounded-lg border border-border p-4"
      aria-label={query.data?.content.name ?? reference.criterionSlug}
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
          params={{
            organizationSlug,
            criterionSlug: reference.criterionSlug,
            revisionNumber: String(reference.revision),
          }}
          className="font-medium underline underline-offset-4"
        >
          {query.data?.content.name ?? reference.criterionSlug}
        </Link>
        <Badge variant="secondary">
          {query.data?.isPublished ? t(($) => $['published']) : t(($) => $['draft'])}
        </Badge>
      </div>
      <ErrorMessage error={query.error ?? revisions.query.error} />
      <CriterionRevisionNotice
        organizationSlug={organizationSlug}
        selectedRevision={reference.revision}
        criterion={revisions.query.data}
      />
      <FieldSelect
        label={t(($) => $['types.selectRevision'])}
        value={String(reference.revision)}
        options={revisions.options}
        disabled={disabled || revisions.query.isPending}
        onChange={(revision) => onChange?.({ ...reference, revision: Number(revision) })}
      />
      <div className="grid gap-4">
        <div className="grid gap-2">
          <h3 className="m-0 text-sm font-semibold">{t(($) => $['content.levelGuidance'])}</h3>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['content.levelGuidanceHelp'])}
          </p>
        </div>
        {reference.levelGuidance.map((guidance, index) => {
          const level = levels.find((level) => level.key === guidance.levelKey);
          return (
            <section
              key={guidance.levelKey}
              className="grid gap-4 rounded-lg bg-muted/40 p-4"
              aria-label={level?.label ?? guidance.levelKey}
            >
              <h4 className="m-0 text-sm font-semibold">{level?.label ?? guidance.levelKey}</h4>
              {level ? (
                <p className="m-0 whitespace-pre-wrap text-sm text-muted-foreground">
                  {level.description}
                </p>
              ) : (
                !query.isPending &&
                !query.error && (
                  <p className="m-0 text-sm text-destructive">
                    {t(($) => $['content.invalidLevel'])}
                  </p>
                )
              )}
              <TextField
                label={t(($) => $['content.levelSignals'])}
                value={guidance.signals}
                rows={3}
                disabled={disabled}
                onChange={(signals) => updateGuidance(index, { signals })}
              />
              <TextField
                label={t(($) => $['content.levelFollowUps'])}
                value={guidance.followUps}
                rows={3}
                disabled={disabled}
                onChange={(followUps) => updateGuidance(index, { followUps })}
              />
              {!disabled && (
                <Button
                  variant="ghost"
                  size="sm"
                  className="justify-self-start"
                  onClick={() =>
                    onChange?.({
                      ...reference,
                      levelGuidance: reference.levelGuidance.filter(
                        (_, position) => position !== index,
                      ),
                    })
                  }
                >
                  <Trash2Icon aria-hidden="true" />
                  {t(($) => $['content.removeLevelGuidance'])}
                </Button>
              )}
            </section>
          );
        })}
        {!disabled && availableLevels.length > 0 && (
          <FieldSelect
            label={t(($) => $['content.addLevelGuidance'])}
            value=""
            options={[
              { value: '', label: t(($) => $['content.chooseLevel']) },
              ...availableLevels.map((level) => ({ value: level.key, label: level.label })),
            ]}
            disabled={query.isPending}
            onChange={(levelKey) => {
              if (levelKey)
                onChange?.({
                  ...reference,
                  levelGuidance: [
                    ...reference.levelGuidance,
                    { levelKey, signals: '', followUps: '' },
                  ],
                });
            }}
          />
        )}
      </div>
      {!disabled && onRemove && (
        <Button variant="ghost" size="sm" className="justify-self-start" onClick={onRemove}>
          <Trash2Icon aria-hidden="true" />
          {t(($) => $['content.removeCriterion'])}
        </Button>
      )}
    </section>
  );
}
