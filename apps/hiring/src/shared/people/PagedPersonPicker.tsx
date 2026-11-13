import { ListPlusIcon } from 'lucide-react';
import { useId } from 'react';
import { useTranslation } from '@umbrine/i18n';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { Button } from '@umbrine/ui/components/button';
export type PersonOption = { id: string; label: string; description: string };
export function PagedPersonPicker({
  label,
  items,
  value,
  search,
  onSearch,
  onSelect,
  pending,
  disabled,
  hasMore,
  onMore,
}: {
  label: string;
  items: PersonOption[];
  value: PersonOption | null;
  search: string;
  onSearch: (value: string) => void;
  onSelect: (value: PersonOption | null) => void;
  pending: boolean;
  disabled: boolean;
  hasMore: boolean;
  onMore: () => void;
}) {
  const id = useId();
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-2">
      <label htmlFor={id} className="text-sm">
        {label}
      </label>
      <Combobox<PersonOption>
        items={items}
        value={value}
        inputValue={search}
        filter={null}
        disabled={disabled}
        itemToStringLabel={(item) => item.label}
        itemToStringValue={(item) => item.id}
        isItemEqualToValue={(a, b) => a.id === b.id}
        onInputValueChange={(text, details) => {
          if (details.reason === 'input-change') {
            onSearch(text);
            onSelect(null);
          }
        }}
        onValueChange={(item) => {
          onSelect(item);
          if (item) onSearch(item.label);
        }}
        autoHighlight
      >
        <ComboboxInput id={id} disabled={disabled} />
        <ComboboxContent>
          <ComboboxEmpty>
            {t(($) => $[pending ? 'registry.searching' : 'pool.noCandidates'])}
          </ComboboxEmpty>
          <ComboboxList>
            {(item: PersonOption) => (
              <ComboboxItem key={item.id} value={item}>
                <span className="grid min-w-0 gap-1">
                  <span>{item.label}</span>
                  <span className="text-xs text-muted-foreground">{item.description}</span>
                </span>
              </ComboboxItem>
            )}
          </ComboboxList>
          {hasMore && (
            <Button variant="outline" size="sm" disabled={pending} onClick={onMore}>
              <ListPlusIcon aria-hidden="true" />
              {t(($) => $['expertise.more'])}
            </Button>
          )}
        </ComboboxContent>
      </Combobox>
    </div>
  );
}
