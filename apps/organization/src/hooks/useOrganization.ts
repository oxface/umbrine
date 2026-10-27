import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { api, type Membership } from '../api';
import { useAccount } from '../account/AccountContext';

export function useOrganization(organizationId: string) {
  const account = useAccount();
  const client = useQueryClient();
  const navigate = useNavigate();

  const organization = useQuery({
    queryKey: ['organization', account.user.id, organizationId],
    queryFn: () => api.organization(organizationId),
  });

  const members = useQuery({
    queryKey: ['members', account.user.id, organizationId],
    queryFn: () => api.members(organizationId),
    enabled: organization.data?.canAdminister === true,
  });

  const history = useQuery({
    queryKey: ['history', account.user.id, organizationId],
    queryFn: () => api.history(organizationId),
    enabled: organization.data?.canAdminister === true,
  });

  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: ['organization', account.user.id, organizationId] }),
      client.invalidateQueries({ queryKey: ['organizations', account.user.id] }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationId] }),
      client.invalidateQueries({ queryKey: ['members', account.user.id, organizationId] }),
    ]);
  }

  const rename = useMutation({
    mutationFn: (name: string) =>
      api.renameOrganization(
        organizationId,
        { name, expectedVersion: organization.data!.version },
        account.csrfToken,
      ),
    onSuccess: refresh,
  });

  const suspend = useMutation({
    mutationFn: (member: Membership) =>
      api.suspendMembership(organizationId, member, account.csrfToken),
    onSuccess: async (_, member) => {
      if (member.userId === account.user.id) {
        await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
        await navigate({ to: '/' });
      } else await refresh();
    },
  });

  return { organization, members, history, rename, suspend };
}
