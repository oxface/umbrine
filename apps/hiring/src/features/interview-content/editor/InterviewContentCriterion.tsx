import { Trash2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useCriterionReference } from '@/shared/criteria/useCriterionReference';
import { CriterionReferenceSummary } from '@/shared/criteria/CriterionReferenceSummary';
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
  const { query, detailQuery, options, name, levels } = useCriterionReference(
    organizationSlug,
    reference,
  );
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
      {query.data && (
        <CriterionReferenceSummary
          organizationSlug={organizationSlug}
          reference={reference}
          revision={query.data}
          criterion={detailQuery.data}
          name={name}
        />
      )}
      <ErrorMessage error={query.error ?? detailQuery.error} />
      <FieldSelect
        label={t(($) => $['types.selectRevision'])}
        value={String(reference.revision)}
        options={options}
        disabled={disabled || detailQuery.isPending || detailQuery.isError || query.isError}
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
