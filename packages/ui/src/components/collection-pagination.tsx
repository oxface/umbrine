import { ChevronLeftIcon, ChevronRightIcon } from 'lucide-react';
import { useLocale, useTranslation, formatNumber } from '@umbrine/i18n';
import { Button } from './button';
import { FieldSelect } from './field-select';
import { cn } from '../lib/utils';

export const collectionPageSizes = [10, 25, 50] as const;

export function CollectionPagination({
  total,
  pageIndex,
  pageSize,
  onPageChange,
  onPageSizeChange,
  compact = false,
}: {
  total: number;
  pageIndex: number;
  pageSize: number;
  onPageChange: (page: number) => void;
  onPageSizeChange: (size: number) => void;
  compact?: boolean;
}) {
  const { t } = useTranslation('common');
  const locale = useLocale();

  const pageCount = Math.max(1, Math.ceil(total / pageSize));

  return (
    <div
      className={cn(
        'flex flex-wrap items-center justify-between border-t border-border',
        compact ? 'gap-2 p-2' : 'gap-4 p-4',
      )}
    >
      <span className="text-xs text-muted-foreground" aria-live="polite">
        {total
          ? t(($) => $['collection-pagination.range'], {
              from: formatNumber(pageIndex * pageSize + 1, locale),
              through: formatNumber(Math.min(total, (pageIndex + 1) * pageSize), locale),
              total: formatNumber(total, locale),
            })
          : t(($) => $['collection-pagination.empty'], { count: 0 })}
      </span>
      <div
        className={cn(
          'grid w-full grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-2',
          !compact && 'sm:flex sm:w-auto',
        )}
      >
        <FieldSelect
          compact
          className="col-span-3 justify-self-start"
          label={t(($) => $['collection-pagination.rowsPerPage'])}
          value={String(pageSize)}
          options={collectionPageSizes.map((size) => ({
            value: String(size),
            label: formatNumber(size, locale),
          }))}
          onChange={(value) => onPageSizeChange(Number(value))}
        />
        <Button
          variant="outline"
          size={compact ? 'sm' : undefined}
          disabled={pageIndex === 0}
          onClick={() => onPageChange(pageIndex - 1)}
        >
          <ChevronLeftIcon aria-hidden="true" />
          {t(($) => $['collection-pagination.previous'])}
        </Button>
        <span className="text-center text-xs text-muted-foreground">
          {t(($) => $['collection-pagination.pageIndicator'], {
            page: formatNumber(pageIndex + 1, locale),
            pages: formatNumber(pageCount, locale),
          })}
        </span>
        <Button
          variant="outline"
          size={compact ? 'sm' : undefined}
          disabled={pageIndex + 1 >= pageCount}
          onClick={() => onPageChange(pageIndex + 1)}
        >
          <ChevronRightIcon aria-hidden="true" />
          {t(($) => $['collection-pagination.next'])}
        </Button>
      </div>
    </div>
  );
}
