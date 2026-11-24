import { RefreshCwIcon, ListPlusIcon } from 'lucide-react';
import { useId, useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { cn } from 'cn';
import { Button } from './button';
import { ErrorMessage } from './error-message';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from './combobox';

type Option = { value: string; label: string };

// A selected record remains known while a server search replaces the result window.
// Typing is a query; only choosing an option changes the business value.
export function FieldSelect({
  label,
  labelHidden = false,
  labelSize = 'xs',
  value,
  options,
  onChange,
  onSearch,
  emptyText,
  loading = false,
  hasMore = false,
  onLoadMore,
  error = null,
  onRetry,
  className,
  compact = false,
  disabled = false,
}: {
  label: string;
  labelHidden?: boolean;
  labelSize?: 'xs' | 'sm';
  value: string;
  options: Option[];
  onChange: (value: string) => void;
  onSearch?: (query: string) => void;
  emptyText?: string;
  loading?: boolean;
  hasMore?: boolean;
  onLoadMore?: () => void;
  error?: Error | null;
  onRetry?: () => void;
  className?: string;
  compact?: boolean;
  disabled?: boolean;
}) {
  const id = useId();
  const { t } = useTranslation('common');
  const [retained, setRetained] = useState<Option | null>(null);
  const [query, setQuery] = useState<string>();
  const available = options.find((option) => option.value === value);
  if (available && (retained?.value !== available.value || retained?.label !== available.label))
    setRetained(available);
  const selected = available ?? (retained?.value === value ? retained : null);
  const items =
    selected && !options.some((option) => option.value === value)
      ? [...options, selected]
      : options;
  return (
    <div
      className={cn(
        'grid min-w-0',
        labelSize === 'sm' ? 'gap-2' : 'gap-1.5',
        compact && 'flex items-center gap-2',
        className,
      )}
    >
      <label
        htmlFor={id}
        className={cn(
          'min-w-0 wrap-break-word font-medium',
          labelSize === 'sm' ? 'text-sm' : 'text-xs text-muted-foreground',
          labelHidden && 'sr-only',
        )}
      >
        {label}
      </label>
      <Combobox
        items={items}
        filteredItems={
          error
            ? []
            : onSearch
              ? options.filter((option) => !query || option.value !== '')
              : undefined
        }
        filter={onSearch ? null : undefined}
        value={selected}
        inputValue={query ?? selected?.label ?? ''}
        disabled={disabled}
        itemToStringLabel={(option) => option.label}
        itemToStringValue={(option) => option.value}
        isItemEqualToValue={(a, b) => a.value === b.value}
        onInputValueChange={(query, details) => {
          if (details.reason === 'input-change') {
            setQuery(query);
            onSearch?.(query);
          }
        }}
        onOpenChange={(open) => {
          if (!open) {
            setQuery(undefined);
            onSearch?.('');
          }
        }}
        onValueChange={(option, details) => {
          if (!option || error) {
            details.cancel();
            return;
          }
          setRetained(option);
          setQuery(undefined);
          onChange(option.value);
        }}
        autoHighlight
      >
        <ComboboxInput id={id} disabled={disabled} className={cn(compact && 'w-24 shrink-0')} />
        <ComboboxContent>
          {!error && (
            <ComboboxEmpty>
              {loading || hasMore
                ? t(($) => $['combobox.loading'])
                : (emptyText ?? t(($) => $['combobox.noResults']))}
            </ComboboxEmpty>
          )}
          <ComboboxList aria-busy={loading}>
            {(option: Option) => (
              <ComboboxItem key={option.value} value={option}>
                {option.label}
              </ComboboxItem>
            )}
          </ComboboxList>
          {error && (
            <div className="px-3 pb-2">
              <ErrorMessage error={error} />
              {onRetry && (
                <Button size="sm" variant="outline" onClick={onRetry}>
                  <RefreshCwIcon aria-hidden="true" />
                  {t(($) => $['feedback.retry'])}
                </Button>
              )}
            </div>
          )}
          {hasMore && onLoadMore && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              className="m-1"
              disabled={loading}
              onClick={onLoadMore}
            >
              <ListPlusIcon aria-hidden="true" />
              {loading ? t(($) => $['combobox.loading']) : t(($) => $['combobox.loadMore'])}
            </Button>
          )}
          {loading && items.length > 0 && !hasMore && (
            <p role="status" className="m-0 px-3 py-2 text-xs text-muted-foreground">
              {t(($) => $['combobox.loading'])}
            </p>
          )}
        </ComboboxContent>
      </Combobox>
    </div>
  );
}
