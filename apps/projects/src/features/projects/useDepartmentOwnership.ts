import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { ownershipApi, type ChangeDepartmentOwnership, type OwnershipKind } from './ownership-api';

const inlineErrors = { errorDisplay: 'inline' } as const;

function ownershipKey(userId: string, organizationSlug: string, kind: OwnershipKind, id: string) {
  return ['department-ownership', userId, organizationSlug, kind, id];
}

export function useDepartmentOwnership(organizationSlug: string, kind: OwnershipKind, id: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ownershipKey(user.id, organizationSlug, kind, id),
    queryFn: () => ownershipApi.read(organizationSlug, kind, id),
    retry: false,
    meta: inlineErrors,
  });
}

export function useTransferDepartmentOwnership(
  organizationSlug: string,
  kind: OwnershipKind,
  id: string,
) {
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = ownershipKey(user.id, organizationSlug, kind, id);

  return useMutation({
    mutationFn: (body: ChangeDepartmentOwnership) =>
      ownershipApi.transfer(organizationSlug, kind, id, body),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData(queryKey, result);
    },
    onError: (error) => {
      if (error instanceof ApiError && [409, 422].includes(error.status))
        return client.invalidateQueries({ queryKey });
    },
    meta: inlineErrors,
  });
}
