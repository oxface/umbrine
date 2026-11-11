import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import type { Tag } from './api';
export function TagChoices({
  tags,
  selected,
  onChange,
  disabled = false,
}: {
  tags: Tag[];
  selected: string[];
  onChange: (selected: string[]) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('growth');
  const groups = new Map<string, Tag[]>();
  for (const tag of tags) {
    const group = tag.group.toLowerCase();
    groups.set(group, [...(groups.get(group) ?? []), tag]);
  }
  return (
    <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      {[...groups].map(([key, values]) => (
        <fieldset
          key={key}
          disabled={disabled}
          className="min-w-0 rounded-lg border border-border p-3"
        >
          <legend className="px-1 text-sm font-medium">
            {values[0].group || t(($) => $.ungrouped)}
          </legend>
          {values.map((tag) => (
            <label key={tag.id} className="flex min-h-11 items-center gap-3 text-sm">
              <Checkbox
                checked={selected.includes(tag.id)}
                disabled={disabled}
                onCheckedChange={(checked) =>
                  onChange(checked ? [...selected, tag.id] : selected.filter((id) => id !== tag.id))
                }
              />
              {tag.name}
            </label>
          ))}
        </fieldset>
      ))}
      {!tags.length && <p className="text-sm">{t(($) => $.noTags)}</p>}
    </div>
  );
}
