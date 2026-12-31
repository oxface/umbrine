import { useState, type ReactNode } from 'react';
import { useQuery, type QueryKey } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';

/**
 * One collapsed history summary whose retained snapshot is read only after the reader expands it.
 * History pages carry action, time and actor only; the entry read repeats the list's admission.
 * The query key must identify the user, organization, subject and entry.
 */
export function HistoryEntryDetails<T>({
  summary,
  queryKey,
  load,
  className = 'my-3 min-w-0 rounded-lg border border-border p-4',
  children,
}: {
  summary: ReactNode;
  queryKey: QueryKey;
  load: () => Promise<T>;
  className?: string;
  children: (entry: T) => ReactNode;
}) {
  const { t } = useTranslation('common');
  const [open, setOpen] = useState(false);
  const entryQuery = useQuery({
    queryKey,
    queryFn: load,
    enabled: open,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <details
      open={open}
      onToggle={(event) => setOpen(event.currentTarget.open)}
      className={className}
    >
      <summary className="cursor-pointer text-sm">{summary}</summary>
      {open && (
        <div className="mt-3 min-w-0">
          <QueryContent state={entryQuery} loading={t(($) => $['audit-history.loadingHistory'])}>
            {children}
          </QueryContent>
        </div>
      )}
    </details>
  );
}
