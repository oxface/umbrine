import { Fragment } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Alert, AlertDescription, AlertTitle } from '@umbrine/ui/components/alert';
import { Button } from '@umbrine/ui/components/button';

export type ChecklistChangeRow = { label: string; value: string };

// Shown when a retained checklist edit was prepared against an older case version. Saving stays
// blocked until the coordinator compares it with the current checklist and confirms it again.
export function ChecklistChangeReview({
  rows,
  disabled,
  onConfirm,
}: {
  rows: ChecklistChangeRow[];
  disabled: boolean;
  onConfirm: () => void;
}) {
  const { t } = useTranslation('personnel');

  return (
    <Alert>
      <AlertTitle>{t(($) => $['checklistReview.title'])}</AlertTitle>
      <AlertDescription className="grid gap-3">
        <p>{t(($) => $['checklistReview.body'])}</p>
        <dl className="m-0 grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1">
          {rows.map((row) => (
            <Fragment key={row.label}>
              <dt className="text-muted-foreground">{row.label}</dt>
              <dd className="m-0">{row.value}</dd>
            </Fragment>
          ))}
        </dl>
        <Button
          type="button"
          size="sm"
          variant="outline"
          className="w-fit"
          disabled={disabled}
          onClick={onConfirm}
        >
          {t(($) => $['checklistReview.confirm'])}
        </Button>
      </AlertDescription>
    </Alert>
  );
}
