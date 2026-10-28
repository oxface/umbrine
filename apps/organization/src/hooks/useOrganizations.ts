import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { api } from '../api';
import { useAccount } from '@umbrine/auth';

export function useOrganizations() {
  const account = useAccount();
  const client = useQueryClient();
  const navigate = useNavigate();

  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', account.user.id],
    queryFn: api.organizations,
  });

  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (name: string) => api.createOrganization(name, account.csrfToken),
    onSuccess: async (organization) => {
      await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
      await navigate({
        to: '/organizations/$organizationSlug',
        params: { organizationSlug: organization.slug },
      });
    },
  });

  return { organizations, create };
}
