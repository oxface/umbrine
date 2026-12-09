import { useState } from 'react';
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, type Invitation } from '../api';
import { useAccount } from '@umbrine/auth';

export function useInvitations(organizationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const [page, setPage] = useState({ index: 0, size: 10 });
  const key = ['invitations', account.user.id, organizationSlug];
  const invitations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: [...key, page],
    queryFn: () => api.invitations(organizationSlug, page),
    placeholderData: keepPreviousData,
  });
  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] }),
    ]);
  }
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (email: string) => api.createInvitation(organizationSlug, email),
    onSuccess: async () => {
      // The newest invitation is on the first page.
      setPage((current) => ({ ...current, index: 0 }));
      await refresh();
    },
  });
  const revoke = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (invitation: Invitation) => api.revokeInvitation(organizationSlug, invitation),
    onSuccess: async () => {
      create.reset();
      await refresh();
    },
  });
  return { invitations, create, revoke, page, setPage };
}
