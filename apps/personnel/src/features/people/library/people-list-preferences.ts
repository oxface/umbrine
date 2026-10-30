export const peopleColumnIds = ['name', 'status', 'changes'] as const;
export type PeopleColumnId = (typeof peopleColumnIds)[number];
export type PeopleFilterId = 'status' | 'changes';
export type PeopleListPreferences = {
  order: PeopleColumnId[];
  visible: Record<PeopleColumnId, boolean>;
  pinned: PeopleFilterId[];
  status: 'any' | 'Draft' | 'Registered';
  changes: 'any' | 'pending' | 'current';
  sort: { id: PeopleColumnId; desc: boolean };
  pageSize: number;
};

export const defaultPeopleListPreferences: PeopleListPreferences = {
  order: [...peopleColumnIds],
  visible: { name: true, status: true, changes: true },
  pinned: ['status'],
  status: 'any',
  changes: 'any',
  sort: { id: 'name', desc: false },
  pageSize: 25,
};

export function isPeopleColumn(value: unknown): value is PeopleColumnId {
  return peopleColumnIds.some((id) => value === id);
}

function record(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {};
}

// Saved browser data is untrusted and may come from an older UI schema.
export function parsePeopleListPreferences(value: unknown): PeopleListPreferences {
  const saved = record(value);
  const order = Array.isArray(saved.order) ? saved.order.filter(isPeopleColumn) : [];
  const visible = record(saved.visible);
  const sort = record(saved.sort);
  const pinned = Array.isArray(saved.pinned)
    ? saved.pinned.filter((id): id is PeopleFilterId => id === 'status' || id === 'changes')
    : defaultPeopleListPreferences.pinned;
  const columns = {
    name: true,
    status: visible.status !== false,
    changes: visible.changes !== false,
  };
  const sortId = isPeopleColumn(sort.id) && columns[sort.id] ? sort.id : 'name';

  return {
    order: [...new Set([...order, ...peopleColumnIds])],
    visible: columns,
    pinned: [...new Set(pinned)],
    status: saved.status === 'Draft' || saved.status === 'Registered' ? saved.status : 'any',
    changes: saved.changes === 'pending' || saved.changes === 'current' ? saved.changes : 'any',
    sort: { id: sortId, desc: sort.desc === true },
    pageSize:
      typeof saved.pageSize === 'number' && [10, 25, 50].includes(saved.pageSize)
        ? saved.pageSize
        : 25,
  };
}
