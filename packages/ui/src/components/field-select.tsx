import { useId, useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { cn } from 'cn';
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
  value,
  options,
  onChange,
  onSearch,
  emptyText,
  loading = false,
  className,
  compact = false,
  disabled = false,
}: {
  label: string;
  value: string;
  options: Option[];
  onChange: (value: string) => void;
  onSearch?: (query: string) => void;
  emptyText?: string;
  loading?: boolean;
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
    <div className={cn('grid min-w-0 gap-1.5', compact && 'flex items-center gap-2', className)}>
      <label htmlFor={id} className="text-xs font-medium text-muted-foreground">
        {label}
      </label>
      <Combobox
        items={items}
        filteredItems={
          onSearch ? options.filter((option) => !query || option.value !== '') : undefined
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
          if (!option) {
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
          <ComboboxEmpty>
            {loading
              ? t(($) => $['combobox.loading'])
              : (emptyText ?? t(($) => $['combobox.noResults']))}
          </ComboboxEmpty>
          <ComboboxList>
            {(option: Option) => (
              <ComboboxItem key={option.value} value={option}>
                {option.label}
              </ComboboxItem>
            )}
          </ComboboxList>
        </ComboboxContent>
      </Combobox>
    </div>
  );
}
