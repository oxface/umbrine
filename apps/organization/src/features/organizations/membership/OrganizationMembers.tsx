import { XIcon, PauseIcon } from 'lucide-react';
import { useState } from 'react';
import {
  AlertDialog,
  AlertDialogTrigger,
  AlertDialogContent,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogCancel,
  AlertDialogAction,
} from '@umbrine/ui/components/alert-dialog';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import type { useOrganization } from '../details/useOrganization';

export function OrganizationMembers({
  state,
  currentUserId,
}: {
  state: ReturnType<typeof useOrganization>;
  currentUserId: string;
}) {
  const { t } = useTranslation('organization');

  const { members, suspend } = state;
  return (
    <Card>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">
          {t(($) => $['organizationMembers.members'])}
        </h2>
        <CardDescription>
          {t(($) => $['organizationMembers.peopleWithAccessToThisOrganization'])}
        </CardDescription>
      </CardHeader>
      <CardContent>
        <ErrorMessage error={members.error ?? suspend.error} />
        {members.isPending && (
          <p role="status">{t(($) => $['organizationMembers.loadingMembers'])}</p>
        )}
        <div className="divide-y divide-border">
          {members.data?.map((member) => (
            <div
              className="member flex flex-wrap items-center gap-3 py-4 first:pt-0 last:pb-0"
              key={member.userId}
            >
              <span
                aria-hidden="true"
                className="grid size-9 shrink-0 place-items-center rounded-full bg-secondary text-secondary-foreground"
              >
                {member.displayName.slice(0, 1).toUpperCase()}
              </span>
              <div className="min-w-0 flex-1 space-y-1">
                <div className="wrap-break-word text-sm font-medium">
                  {member.displayName}
                  {member.userId === currentUserId && (
                    <span className="font-normal text-muted-foreground">
                      {' '}
                      {t(($) => $['organizationMembers.you'])}
                    </span>
                  )}
                </div>
                <div className="flex flex-wrap gap-2">
                  <Badge variant="secondary">
                    {member.isActive
                      ? member.canAdminister
                        ? t(($) => $['organizationMembers.administrator'])
                        : t(($) => $['organizationMembers.member'])
                      : t(($) => $['organizationMembers.suspended'])}
                  </Badge>
                  {member.canManageBusinessGrants && (
                    <span className="text-xs text-muted-foreground">
                      {t(($) => $['organizationMembers.businessGrantAuthority'])}
                    </span>
                  )}
                </div>
              </div>
              {member.isActive && (
                <SuspendMembershipButton
                  name={member.displayName}
                  disabled={suspend.isPending}
                  onConfirm={() => suspend.mutate(member)}
                />
              )}
            </div>
          ))}
        </div>
      </CardContent>
    </Card>
  );
}

function SuspendMembershipButton({
  name,
  disabled,
  onConfirm,
}: {
  name: string;
  disabled: boolean;
  onConfirm: () => void;
}) {
  const { t } = useTranslation('organization');
  const { t: common } = useTranslation('common');
  const [open, setOpen] = useState(false);

  return (
    <AlertDialog open={open} onOpenChange={setOpen}>
      <AlertDialogTrigger
        render={<Button variant="outline" size="sm" className="text-destructive" />}
        disabled={disabled}
      >
        {t(($) => $['organizationMembers.suspend'])}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $['organizationMembers.suspendTitle'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['organizationMembers.suspendConfirm'], { name })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>
            <XIcon aria-hidden="true" />
            {common(($) => $['actions.cancel'])}
          </AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={disabled}
            onClick={() => {
              setOpen(false);
              onConfirm();
            }}
          >
            <PauseIcon aria-hidden="true" />
            {t(($) => $['organizationMembers.suspend'])}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
