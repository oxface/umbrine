import { useState } from 'react';
import { personOptionLabel, type PeoplePickerOption } from '../lib/people-picker';

export function usePeoplePicker(
  items: PeoplePickerOption[],
  value: string,
  onChange: (id: string) => void,
  locale: string,
) {
  const [query, setQuery] = useState<{ text: string; selectedId: string } | null>(null);
  const [role, setRole] = useState('');
  const [connectedOnly, setConnectedOnly] = useState(false);
  const roles = [
    ...new Map(items.flatMap((item) => item.roles).map((item) => [item.id, item])).values(),
  ].sort((a, b) => a.label.localeCompare(b.label, locale) || a.id.localeCompare(b.id));
  const activeRole = roles.some((item) => item.id === role) ? role : '';

  const available = items
    .filter(
      (item) =>
        (!activeRole || item.roles.some((itemRole) => itemRole.id === activeRole)) &&
        (!connectedOnly || item.relationships.length > 0),
    )
    .sort(
      (a, b) =>
        Number(!!b.suggested) - Number(!!a.suggested) ||
        a.label.localeCompare(b.label, locale) ||
        a.id.localeCompare(b.id),
    );
  const selected = available.find((item) => item.id === value);
  const inputValue =
    query?.selectedId === value ? query.text : selected ? personOptionLabel(selected) : '';
  const clearChoice = () => {
    setQuery(null);
    onChange('');
  };
  return {
    roles,
    activeRole,
    connectedOnly,
    available,
    selected,
    inputValue,
    changeRole: (next: string) => {
      setRole(next);
      clearChoice();
    },
    changeConnections: (next: boolean) => {
      setConnectedOnly(next);
      clearChoice();
    },
    editQuery: (text: string) => {
      setQuery({ text, selectedId: '' });
      onChange('');
    },
    select: (item: PeoplePickerOption | null) => {
      setQuery(null);
      onChange(item?.id ?? '');
    },
  };
}
