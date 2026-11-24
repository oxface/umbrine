import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  structureApi,
  type StructureDefinitionKind,
  type StructureVersion,
  type StructureWorkspace,
} from './api';

export function useOrganizationStructure(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const key = ['organization-structure', user.id, organizationSlug];
  const query = useQuery({
    queryKey: key,
    queryFn: () => structureApi.read(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  async function accept(next: StructureWorkspace) {
    await client.cancelQueries({ queryKey: key });
    client.setQueryData(key, next);
    await client.invalidateQueries({ queryKey: ['history', user.id, organizationSlug] });
  }

  const save = useMutation({
    mutationFn: ({
      id,
      kind,
      ...values
    }: {
      id?: string;
      kind: StructureDefinitionKind;
      name: string;
      parentId: string | null;
      expectedVersion: StructureVersion;
    }) =>
      id
        ? structureApi.revise(organizationSlug, id, values)
        : structureApi.create(organizationSlug, { kind, ...values }),
    onSuccess: accept,
    meta: { errorDisplay: 'inline' },
  });
  const archive = useMutation({
    mutationFn: ({ id, version }: { id: string; version: StructureVersion }) =>
      structureApi.archive(organizationSlug, id, version),
    onSuccess: accept,
    meta: { errorDisplay: 'inline' },
  });

  return { query, save, archive, accept };
}
