import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import type { InboxPage } from './api';
import { inboxTaskKey, type InboxItem } from './inbox-item';
import { useInboxTaskLabels } from './inbox-presentation';

export function InboxTaskList({
  data,
  selectedKey,
  pageIndex,
  pageSize,
  onSelect,
  onPageChange,
}: {
  data: InboxPage;
  selectedKey?: string;
  pageIndex: number;
  pageSize: number;
  onSelect: (item: InboxItem) => Promise<void>;
  onPageChange: (index: number, size?: number) => Promise<void>;
}) {
  const { t } = useTranslation('employee');
  const taskLabels = useInboxTaskLabels();
  const total = Number(data.totalCount);
  const hasItems = data.items.length > 0;

  return (
    <section
      aria-label={t(($) => $.pendingWork)}
      className={`min-w-0 lg:sticky lg:top-4 lg:max-h-[calc(100dvh-2rem)] lg:overflow-y-auto lg:px-0.5 ${selectedKey ? 'hidden lg:block' : ''}`}
    >
      {hasItems ? (
        <ul className="m-0 grid list-none gap-2 p-0">
          {data.items.map((item) => {
            const key = inboxTaskKey(item);
            const labels = taskLabels(item);
            const detail = labels.dates ?? labels.person;
            return (
              <li key={key} className="min-w-0">
                <button
                  type="button"
                  aria-pressed={key === selectedKey}
                  onClick={() => void onSelect(item)}
                  className="block w-full min-w-0 space-y-1 rounded-lg border border-border bg-card p-3 text-start wrap-break-word hover:border-primary/60 focus-visible:outline-2 focus-visible:outline-ring aria-pressed:border-primary aria-pressed:bg-accent"
                >
                  <span className="block text-sm font-medium text-primary">{labels.action}</span>
                  <span className="block font-medium">{labels.title}</span>
                  {labels.stage && (
                    <span className="block text-sm text-muted-foreground">{labels.stage}</span>
                  )}
                  {detail && <span className="block text-sm text-muted-foreground">{detail}</span>}
                </button>
              </li>
            );
          })}
        </ul>
      ) : (
        <p role="status" className="rounded-lg border border-border bg-card p-3">
          {t(($) => $[pageIndex > 0 ? 'empty' : 'emptyInbox'])}
        </p>
      )}
      {hasItems && (total > pageSize || pageIndex > 0) && (
        <div className="mt-3 rounded-lg border border-border bg-card">
          <CollectionPagination
            compact
            total={total}
            pageIndex={pageIndex}
            pageSize={pageSize}
            onPageChange={(index) => void onPageChange(index)}
            onPageSizeChange={(size) => void onPageChange(0, size)}
          />
        </div>
      )}
      {!hasItems && pageIndex > 0 && (
        <Button variant="outline" className="mt-3" onClick={() => void onPageChange(0)}>
          {t(($) => $.firstPage)}
        </Button>
      )}
    </section>
  );
}
