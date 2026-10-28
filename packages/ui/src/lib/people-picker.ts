export interface PeoplePickerOption {
  id: string;
  label: string;
  reference: string;
  roles: { id: string; label: string }[];
  relationships: { id: string; label: string }[];
  suggested?: boolean;
}
export const personOptionLabel = (item: PeoplePickerOption) => `${item.label} · ${item.reference}`;
export function personOptionMatches(item: PeoplePickerOption, query: string, locale: string) {
  return [
    personOptionLabel(item),
    ...item.roles.map((role) => role.label),
    ...item.relationships.map((relationship) => relationship.label),
  ]
    .join(' ')
    .toLocaleLowerCase(locale)
    .includes(query.trim().toLocaleLowerCase(locale));
}
