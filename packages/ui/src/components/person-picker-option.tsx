import { useTranslation } from '@umbrine/i18n';
import { Badge } from './badge';
import { ComboboxItem } from './combobox';
import type { PeoplePickerOption } from '../lib/people-picker';

export function PersonPickerOption({
  item,
  currentUserId,
}: {
  item: PeoplePickerOption;
  currentUserId: string;
}) {
  const { t } = useTranslation('common');
  return (
    <ComboboxItem value={item} className="items-start py-3">
      <span className="flex min-w-0 flex-col gap-1.5">
        <span className="flex flex-wrap items-center gap-2">
          <span className="wrap-break-word font-medium">{item.label}</span>
          {item.id === currentUserId && (
            <Badge variant="outline">{t(($) => $['peoplePicker.you'])}</Badge>
          )}
          {item.suggested && (
            <Badge variant="secondary">{t(($) => $['peoplePicker.suggested'])}</Badge>
          )}
        </span>
        {item.relationships.map((relationship) => (
          <span key={relationship.id} className="wrap-break-word text-xs text-primary">
            {relationship.label}
          </span>
        ))}
        {item.roles.length > 0 && (
          <span className="flex flex-wrap gap-1">
            {item.roles.map((role) => (
              <Badge
                key={role.id}
                variant="secondary"
                className="max-w-full whitespace-normal wrap-break-word"
              >
                {role.label}
              </Badge>
            ))}
          </span>
        )}
        <span className="text-xs text-muted-foreground">{item.reference}</span>
      </span>
    </ComboboxItem>
  );
}
