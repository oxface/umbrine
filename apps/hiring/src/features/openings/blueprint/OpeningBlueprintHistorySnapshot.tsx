import { useTranslation } from '@umbrine/i18n';
function record(value: unknown): Record<string, unknown> | undefined {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : undefined;
}
export function OpeningBlueprintHistorySnapshot({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  const snapshot = record(record(payload)?.Blueprint);
  if (!snapshot) return null;
  const sections = Array.isArray(snapshot.Sections)
    ? snapshot.Sections.map(record).filter((value) => value !== undefined)
    : [];
  return (
    <div className="grid gap-3 text-sm">
      {typeof snapshot.Name === 'string' && (
        <strong className="wrap-break-word">{snapshot.Name}</strong>
      )}
      {typeof snapshot.Description === 'string' && (
        <p className="m-0 whitespace-pre-wrap wrap-break-word">{snapshot.Description}</p>
      )}
      <p className="m-0">
        {t(($) => $['blueprint.totalBudget'])}:{' '}
        {typeof snapshot.TotalMinutes === 'number'
          ? snapshot.TotalMinutes
          : t(($) => $['blueprint.unknown'])}
      </p>
      {sections.map((section, index) => (
        <div key={index} className="grid gap-1 rounded-md border border-border p-3">
          <strong className="wrap-break-word">
            {index + 1}.{' '}
            {typeof section.Title === 'string' ? section.Title : t(($) => $['blueprint.untitled'])}
          </strong>
          <p className="m-0 wrap-break-word">
            {typeof section.Responsibility === 'string' ? section.Responsibility : ''} ·{' '}
            {typeof section.Minutes === 'number'
              ? t(($) => $['blueprint.minutes'], { count: section.Minutes })
              : t(($) => $['blueprint.unknown'])}
          </p>
          {typeof section.Objective === 'string' && (
            <p className="m-0 whitespace-pre-wrap wrap-break-word">{section.Objective}</p>
          )}
        </div>
      ))}
    </div>
  );
}
