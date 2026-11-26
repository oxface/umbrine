import { XIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import type { AbsenceRequestOptions, LeaveApproverSuggestion } from './api';

export function personOptions(people: AbsenceRequestOptions['coverers']) {
  return people.map(({ userId, displayName }) => ({ value: userId, label: displayName }));
}

export function LeavePeopleFields({
  options,
  suggestions,
  suggestionsUnavailable,
  approverUserIds,
  coveringUserId,
  onApproversChange,
  onCovererChange,
  disabled,
}: {
  options: AbsenceRequestOptions;
  suggestions: LeaveApproverSuggestion[];
  suggestionsUnavailable: boolean;
  approverUserIds: string[];
  coveringUserId: string;
  onApproversChange: (ids: string[]) => void;
  onCovererChange: (id: string) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('leave');
  const available = options.approvers.filter(({ userId }) => !approverUserIds.includes(userId));
  const suggested = suggestions.filter(({ userId }) =>
    available.some((person) => person.userId === userId),
  );
  const names = new Map(options.approvers.map(({ userId, displayName }) => [userId, displayName]));

  return (
    <div className="grid gap-4">
      <fieldset className="grid min-w-0 gap-2">
        <legend className="mb-2 text-sm font-medium">{t(($) => $.approvers)}</legend>
        {approverUserIds.length > 0 && (
          <ul className="m-0 flex list-none flex-wrap gap-2 p-0">
            {approverUserIds.map((id) => {
              const name = names.get(id) ?? t(($) => $.memberUnavailable);
              return (
                <li
                  key={id}
                  className="flex min-w-0 items-center gap-1 rounded-lg bg-muted py-1 pl-2 pr-1 text-sm"
                >
                  <span className="wrap-break-word">{name}</span>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon-sm"
                    aria-label={t(($) => $.removeApprover, { name })}
                    disabled={disabled}
                    onClick={() =>
                      onApproversChange(approverUserIds.filter((person) => person !== id))
                    }
                  >
                    <XIcon aria-hidden="true" />
                  </Button>
                </li>
              );
            })}
          </ul>
        )}
        {suggested.length > 0 && (
          <section
            aria-label={t(($) => $.suggestedApprovers)}
            className="grid gap-2 rounded-lg border border-border p-3"
          >
            <h3 className="m-0 text-sm font-medium">{t(($) => $.suggestedApprovers)}</h3>
            <ul className="m-0 grid list-none gap-2 p-0">
              {suggested.map((person) => (
                <li
                  key={person.userId}
                  className="flex flex-wrap items-center justify-between gap-2"
                >
                  <div className="min-w-0">
                    <p className="m-0 wrap-break-word text-sm font-medium">{person.displayName}</p>
                    <p className="m-0 wrap-break-word text-xs text-muted-foreground">
                      {person.projectNames.join(', ')}
                    </p>
                  </div>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={disabled}
                    onClick={() => onApproversChange([...approverUserIds, person.userId])}
                  >
                    {t(($) => $.addSuggestedApprover, { name: person.displayName })}
                  </Button>
                </li>
              ))}
            </ul>
          </section>
        )}
        {suggestionsUnavailable && (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $.suggestionsUnavailable)}</p>
        )}
        {options.approvers.length === 0 ? (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noApprovers)}</p>
        ) : (
          available.length > 0 && (
            <FieldSelect
              label={t(($) => $.addApprover)}
              value=""
              options={personOptions(available)}
              onChange={(id) => onApproversChange([...approverUserIds, id])}
              disabled={disabled}
            />
          )
        )}
      </fieldset>
      {options.coverers.length === 0 ? (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noCoverers)}</p>
      ) : (
        <FieldSelect
          label={t(($) => $.coverer)}
          value={coveringUserId}
          options={personOptions(options.coverers)}
          onChange={onCovererChange}
          disabled={disabled}
        />
      )}
    </div>
  );
}
