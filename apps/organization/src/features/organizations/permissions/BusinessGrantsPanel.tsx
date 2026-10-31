import { BusinessPermissionGroups } from './BusinessPermissionGroups';
import { activeMemberRoles } from './business-role-selectors';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../api';
import { useAccount } from '@umbrine/auth';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import { permissionLabel } from '@umbrine/api-client';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';

export function BusinessGrantsPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('organization');
  const locale = useLocale();

  const account = useAccount();
  const client = useQueryClient();
  const key = ['business-grants', account.user.id, organizationSlug];
  const [pending, setPending] = useState<{
    userId: string;
    permission: string;
    isGranted: boolean;
  } | null>(null);
  const grants = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: key,
    queryFn: () => api.businessGrants(organizationSlug),
  });
  const change = useMutation({
    meta: { errorDisplay: 'inline' },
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
      api.changeBusinessGrant(organizationSlug, userId, { permission, isGranted, expectedVersion }),
    onSettled: () => setPending(null),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: key });
      await client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] });
    },
  });
  return (
    <Card role="region" aria-labelledby="business-grants-heading">
      <CardHeader>
        <h2 id="business-grants-heading" className="m-0 text-base font-semibold">
          {t(($) => $['businessGrantsPanel.businessPermissions'])}
        </h2>
        <CardDescription>
          {t(($) => $['businessGrantsPanel.thesePermissionsCoverThisOrganizationSPeopleGrant'])}
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-5">
        <ErrorMessage error={grants.error ?? change.error} />
        {grants.isPending && (
          <p role="status">{t(($) => $['businessGrantsPanel.loadingPermissions'])}</p>
        )}
        {grants.data?.members.map((member) => (
          <fieldset
            key={member.userId}
            className="min-w-0 rounded-xl border border-border p-4 sm:p-5"
            disabled={change.isPending || pending !== null}
          >
            <legend className="max-w-full wrap-break-word px-2 text-sm font-medium">
              {member.displayName}
              {!member.isActive && t(($) => $['businessGrantsPanel.suspended'])}
            </legend>
            <div className="mb-3 flex flex-wrap gap-2">
              {activeMemberRoles(grants.data, member.userId).map((role) => (
                <Badge key={role.id} variant="secondary">
                  {t(($) => $['roles.sources'], { names: role.name })}
                </Badge>
              ))}
            </div>
            <BusinessPermissionGroups permissions={grants.data.permissions}>
              {(permission) => {
                const grant = grants.data.grants.find(
                  (item) => item.userId === member.userId && item.permission === permission.key,
                );
                return (
                  <label className="flex items-start gap-2.5" key={permission.key}>
                    <Checkbox
                      className="mt-0.5"
                      aria-label={t(($) => $['businessGrantsPanel.permissionForMember'], {
                        permission: permissionLabel(permission.key, locale),
                        name: member.displayName,
                      })}
                      checked={
                        pending?.userId === member.userId && pending.permission === permission.key
                          ? pending.isGranted
                          : (grant?.isGranted ?? false)
                      }
                      disabled={
                        change.isPending ||
                        pending !== null ||
                        (!member.isActive && !grant?.isGranted)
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
                    <span className="min-w-0 wrap-break-word">
                      {permissionLabel(permission.key, locale)}
                    </span>
                  </label>
                );
              }}
            </BusinessPermissionGroups>
          </fieldset>
        ))}
      </CardContent>
    </Card>
  );
}
