import { useLocale, useTranslation } from '@umbrine/i18n';
import { Checkbox } from './checkbox';
import { FieldSelect } from './field-select';
import { Combobox, ComboboxInput, ComboboxContent, ComboboxList, ComboboxEmpty } from './combobox';

export type { PeoplePickerOption } from '../lib/people-picker';
import {
  personOptionLabel,
  personOptionMatches,
  type PeoplePickerOption,
} from '../lib/people-picker';
import { usePeoplePicker } from '../hooks/use-people-picker';
import { PersonPickerOption } from './person-picker-option';

// Applications supply authorized candidates and relationship labels. These filters only narrow
// that set; the owning module still validates eligibility when accepting a command.
export function PeoplePicker({
  id,
  label,
  placeholder,
  emptyText,
  items,
  value,
  onChange,
  currentUserId,
  showConnections = false,
  disabled = false,
}: {
  id: string;
  label: string;
  placeholder: string;
  emptyText: string;
  items: PeoplePickerOption[];
  value: string;
  onChange: (id: string) => void;
  currentUserId: string;
  showConnections?: boolean;
  disabled?: boolean;
}) {
  const { t } = useTranslation('common');
  const locale = useLocale();
  const picker = usePeoplePicker(items, value, onChange, locale);

  return (
    <div className="flex min-w-0 flex-col gap-3">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <FieldSelect
          label={t(($) => $['peoplePicker.role'])}
          value={picker.activeRole}
          options={[
            { value: '', label: t(($) => $['peoplePicker.allRoles']) },
            ...picker.roles.map((role) => ({ value: role.id, label: role.label })),
          ]}
          className="min-w-0 sm:w-56"
          disabled={disabled}
          onChange={picker.changeRole}
        />
        {showConnections && (
          <label className="flex min-h-11 items-center gap-2.5 text-sm">
            <Checkbox
              checked={picker.connectedOnly}
              disabled={disabled}
              onCheckedChange={picker.changeConnections}
            />
            {t(($) => $['peoplePicker.connectedOnly'])}
          </label>
        )}
      </div>
      <div className="grid min-w-0 gap-2">
        <label htmlFor={id}>{label}</label>
        <Combobox
          items={picker.available}
          value={picker.selected ?? null}
          inputValue={picker.inputValue}
          locale={locale}
          disabled={disabled}
          itemToStringLabel={personOptionLabel}
          itemToStringValue={(item) => item.id}
          isItemEqualToValue={(a, b) => a.id === b.id}
          filter={(item, query) => personOptionMatches(item, query, locale)}
          onInputValueChange={(text, details) => {
            if (details.reason === 'input-change') picker.editQuery(text);
          }}
          onValueChange={picker.select}
          autoHighlight
        >
          <ComboboxInput id={id} placeholder={placeholder} showClear disabled={disabled} />
          <ComboboxContent>
            <ComboboxEmpty>{emptyText}</ComboboxEmpty>
            <ComboboxList>
              {(item: PeoplePickerOption) => (
                <PersonPickerOption key={item.id} item={item} currentUserId={currentUserId} />
              )}
            </ComboboxList>
          </ComboboxContent>
        </Combobox>
      </div>
    </div>
  );
}
