import { useEffect } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { api, type Membership, type ReadmitMembership, type ScheduleSuspension } from '../api';
import { workingCalendarQueryKey } from '../calendar/working-calendar-query';
import { useAccount } from '@umbrine/auth';

export function useOrganization(organizationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const navigate = useNavigate();

  const organization = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organization', account.user.id, organizationSlug],
    queryFn: () => api.organization(organizationSlug),
  });

  const members = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['members', account.user.id, organizationSlug],
    queryFn: () => api.members(organizationSlug),
    enabled:
      organization.data?.canAdminister === true ||
      organization.data?.canManageBusinessGrants === true,
    refetchInterval: (query) =>
      query.state.data?.some((member) => member.isActive && member.suspensionAt) ? 15_000 : false,
  });

  const history = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['history', account.user.id, organizationSlug],
    queryFn: () => api.history(organizationSlug),
    enabled: organization.data?.canAdminister === true,
  });

  async function refresh() {
    await Promise.all([
      client.invalidateQueries({ queryKey: ['organization', account.user.id, organizationSlug] }),
      client.invalidateQueries({ queryKey: ['organizations', account.user.id] }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] }),
      client.invalidateQueries({ queryKey: ['members', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['business-grants', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({
        queryKey: workingCalendarQueryKey(account.user.id, organizationSlug),
      }),
    ]);
  }

  const rename = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (body: Parameters<typeof api.renameOrganization>[1]) =>
      api.renameOrganization(organizationSlug, body),
    onSuccess: refresh,
  });

  const changeSlug = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (body: Parameters<typeof api.changeOrganizationSlug>[1]) =>
      api.changeOrganizationSlug(organizationSlug, body),
    onSuccess: async (updated) => {
      client.setQueryData(['organization', account.user.id, updated.slug], updated);
      client.setQueryData(['organization', account.user.id, organizationSlug], updated);
      await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
      // The same canonical-navigation effect handles changed slugs, aliases and legacy links.
    },
  });

  const canonicalSlug = organization.data?.slug;
  useEffect(() => {
    if (!changeSlug.isPending && canonicalSlug && canonicalSlug !== organizationSlug)
      void navigate({
        to: '/organizations/$organizationSlug',
        params: { organizationSlug: canonicalSlug },
        replace: true,
      });
  }, [canonicalSlug, organizationSlug, navigate, changeSlug.isPending]);

  const suspend = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (member: Membership) => api.suspendMembership(organizationSlug, member),
    onSuccess: async (_, member) => {
      if (member.userId === account.user.id) {
        await client.invalidateQueries({ queryKey: ['organizations', account.user.id] });
        await navigate({ to: '/' });
      } else await refresh();
    },
  });

  const scheduleSuspension = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: ({ userId, body }: { userId: string; body: ScheduleSuspension }) =>
      api.scheduleMembershipSuspension(organizationSlug, userId, body),
    onSuccess: refresh,
    onError: refresh,
  });

  const cancelSuspension = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (member: Membership) => api.cancelMembershipSuspension(organizationSlug, member),
    onSuccess: refresh,
    onError: refresh,
  });

  const changeTechnicalAdministration = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (member: Membership) =>
      api.changeTechnicalAdministration(organizationSlug, member.userId, {
        expectedVersion: member.version,
        isGranted: !member.canAdminister,
      }),
    onSuccess: refresh,
    onError: refresh,
  });

  const changeBusinessGrantAuthority = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (member: Membership) =>
      api.changeBusinessGrantAuthority(organizationSlug, member.userId, {
        expectedVersion: member.version,
        isGranted: !member.canManageBusinessGrants,
      }),
    onSuccess: refresh,
    onError: refresh,
  });

  const readmit = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: ({ userId, body }: { userId: string; body: ReadmitMembership }) =>
      api.readmitMembership(organizationSlug, userId, body),
    onSuccess: refresh,
    onError: refresh,
  });

  return {
    readmit,
    organization,
    members,
    history,
    rename,
    changeSlug,
    suspend,
    scheduleSuspension,
    cancelSuspension,
    changeTechnicalAdministration,
    changeBusinessGrantAuthority,
  };
}
