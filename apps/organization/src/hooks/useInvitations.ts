import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, type Invitation } from '../api';
import { useAccount } from '@umbrine/auth';

export function useInvitations(organizationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const key = ['invitations', account.user.id, organizationSlug];
  const invitations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: key,
    queryFn: () => api.invitations(organizationSlug),
  });
  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] }),
    ]);
  }
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (email: string) => api.createInvitation(organizationSlug, email, account.csrfToken),
    onSuccess: refresh,
  });
  const revoke = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (invitation: Invitation) =>
      api.revokeInvitation(organizationSlug, invitation, account.csrfToken),
    onSuccess: async () => {
      create.reset();
      await refresh();
    },
  });
  return { invitations, create, revoke };
}
