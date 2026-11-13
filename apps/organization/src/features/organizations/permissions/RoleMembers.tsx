import { Trash2Icon, UserPlusIcon } from 'lucide-react';
import { activeMemberRoles } from './business-role-selectors';
import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PeoplePicker } from '@umbrine/ui/components/people-picker';
import { api, type Role, type GrantAdministration } from '../api';

export function RoleMembers({
  organizationSlug,
  role,
  data,
  invalidate,
}: {
  organizationSlug: string;
  role: Role;
  data: GrantAdministration;
  invalidate: () => Promise<unknown>;
}) {
  const { t } = useTranslation('organization');
  const account = useAccount();
  const [selected, setSelected] = useState('');
  const assigned = data.roleMemberships.filter((x) => x.roleId === role.id && x.isAssigned);
  const available = data.members.filter(
    (x) => x.isActive && !assigned.some((a) => a.userId === x.userId),
  );
  const member = available.find((x) => x.userId === selected);
  const change = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: ({ userId, isAssigned }: { userId: string; isAssigned: boolean }) =>
      api.changeRoleMember(organizationSlug, role.slug, userId, {
        isAssigned,
        expectedVersion:
          data.roleMemberships.find((x) => x.roleId === role.id && x.userId === userId)?.version ??
          0,
      }),
    onSuccess: async () => {
      setSelected('');
      await invalidate();
    },
  });
  return (
    <div className="flex flex-col gap-4">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['roles.members'])}</h3>
      {assigned.length === 0 && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['roles.noMembers'])}</p>
      )}
      <ul className="m-0 flex list-none flex-col gap-2 p-0">
        {assigned.map((assignment) => {
          const target = data.members.find((x) => x.userId === assignment.userId);
          return (
            <li
              key={assignment.userId}
              className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-border p-3"
            >
              <span className="min-w-0 wrap-break-word">
                {target?.displayName ?? assignment.userId}
                {!target?.isActive && (
                  <span className="ml-2 text-xs text-muted-foreground">
                    {t(($) => $['roles.inactiveMember'])}
                  </span>
                )}
              </span>
              <Button
                variant="outline"
                size="sm"
                aria-label={t(($) => $['roles.removeMember'], {
                  name: target?.displayName ?? assignment.userId,
                })}
                disabled={change.isPending}
                onClick={() => change.mutate({ userId: assignment.userId, isAssigned: false })}
              >
                <Trash2Icon aria-hidden="true" />
                {t(($) => $['roles.remove'])}
              </Button>
            </li>
          );
        })}
      </ul>
      {role.isActive ? (
        <div className="flex flex-col items-stretch gap-3 sm:flex-row sm:items-end">
          <div className="min-w-0 flex-1 space-y-2">
            <PeoplePicker
              id="role-member"
              label={t(($) => $['roles.member'])}
              placeholder={t(($) => $['roles.chooseMember'])}
              emptyText={t(($) => $['roles.noCandidates'])}
              items={available.map((candidate) => ({
                id: candidate.userId,
                label: candidate.displayName,
                reference: candidate.userId.slice(-8),
                roles: activeMemberRoles(data, candidate.userId).map((existing) => ({
                  id: existing.id,
                  label: existing.name,
                })),
                relationships: [],
              }))}
              value={selected}
              onChange={setSelected}
              currentUserId={account.user.id}
              disabled={change.isPending}
            />
          </div>
          <Button
            disabled={!member || change.isPending}
            onClick={() => member && change.mutate({ userId: member.userId, isAssigned: true })}
          >
            <UserPlusIcon aria-hidden="true" />
            {t(($) => $['roles.assign'])}
          </Button>
        </div>
      ) : (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['roles.inactiveDescription'])}
        </p>
      )}
      <ErrorMessage error={change.error} />
      {change.isSuccess && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $['roles.membersUpdated'])}
        </p>
      )}
    </div>
  );
}
