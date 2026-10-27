import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, type Invitation } from '../api';
import { useAccount } from '../account/AccountContext';

export function useInvitations(organizationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const key = ['invitations', account.user.id, organizationSlug];
  const invitations = useQuery({ queryKey: key, queryFn: () => api.invitations(organizationSlug) });
  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] }),
    ]);
  }
  const create = useMutation({
    mutationFn: (email: string) => api.createInvitation(organizationSlug, email, account.csrfToken),
    onSuccess: refresh,
  });
  const revoke = useMutation({
    mutationFn: (invitation: Invitation) =>
      api.revokeInvitation(organizationSlug, invitation, account.csrfToken),
    onSuccess: async () => {
      create.reset();
      await refresh();
    },
  });
  return { invitations, create, revoke };
}
