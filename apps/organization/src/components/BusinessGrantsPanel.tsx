import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../api';
import { useAccount } from '@umbrine/auth';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Checkbox } from '@umbrine/ui/components/checkbox';

export function BusinessGrantsPanel({ organizationSlug }: { organizationSlug: string }) {
  const account = useAccount();
  const client = useQueryClient();
  const key = ['business-grants', account.user.id, organizationSlug];
  const [pending, setPending] = useState<{
    userId: string;
    permission: string;
    isGranted: boolean;
  } | null>(null);
  const grants = useQuery({ queryKey: key, queryFn: () => api.businessGrants(organizationSlug) });
  const change = useMutation({
    mutationFn: ({
      userId,
      permission,
      isGranted,
      expectedVersion,
    }: {
      userId: string;
      permission: string;
      isGranted: boolean;
      expectedVersion: string | number;
    }) =>
      api.changeBusinessGrant(
        organizationSlug,
        userId,
        { permission, isGranted, expectedVersion },
        account.csrfToken,
      ),
    onSettled: () => setPending(null),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: key });
      await client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] });
    },
  });
  return (
    <section className="panel" aria-labelledby="business-grants-heading">
      <h2 id="business-grants-heading">Business permissions</h2>
      <p>
        These permissions cover this organization’s people. Grant authority and technical
        administration are managed separately.
      </p>
      <ErrorMessage error={grants.error ?? change.error} />
      {grants.isPending && <p role="status">Loading permissions…</p>}
      {grants.data?.members.map((member) => (
        <fieldset key={member.userId} disabled={change.isPending || pending !== null}>
          <legend>
            {member.displayName}
            {!member.isActive && ' (suspended)'}
          </legend>
          {grants.data.permissions.map((permission) => {
            const grant = grants.data.grants.find(
              (item) => item.userId === member.userId && item.permission === permission.key,
            );
            return (
              <label className="my-2 flex items-center gap-2.5" key={permission.key}>
                <Checkbox
                  aria-label={`${permission.name} for ${member.displayName}`}
                  checked={
                    pending?.userId === member.userId && pending.permission === permission.key
                      ? pending.isGranted
                      : (grant?.isGranted ?? false)
                  }
                  disabled={
                    change.isPending || pending !== null || (!member.isActive && !grant?.isGranted)
                  }
                  onCheckedChange={(checked) => {
                    const desired = {
                      userId: member.userId,
                      permission: permission.key,
                      isGranted: checked,
                    };
                    setPending(desired);
                    change.mutate({ ...desired, expectedVersion: grant?.version ?? 0 });
                  }}
                />
                {permission.name}
              </label>
            );
          })}
        </fieldset>
      ))}
    </section>
  );
}
