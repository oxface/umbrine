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
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Card, CardHeader, CardDescription, CardContent } from '@umbrine/ui/components/card';
import { useWorkingCalendar } from '../calendar/working-calendar-query';
import type { useOrganization } from '../details/useOrganization';
import type { Membership } from '../api';
import { ReadmitMembershipPanel } from './ReadmitMembershipPanel';
import { ScheduleSuspensionPanel } from './ScheduleSuspensionPanel';

export function OrganizationMembers({
  state,
  currentUserId,
  organizationSlug,
}: {
  state: ReturnType<typeof useOrganization>;
  currentUserId: string;
  organizationSlug: string;
}) {
  const { t } = useTranslation('organization');

  const locale = useLocale();
  const { calendar } = useWorkingCalendar(organizationSlug);
  const zone = calendar.data?.timeZoneId;
  const {
    members,
    suspend,
    scheduleSuspension,
    cancelSuspension,
    readmit,
    changeTechnicalAdministration,
    changeBusinessGrantAuthority,
  } = state;
  const canAdminister = state.organization.data?.canAdminister === true;
  const canManageBusinessGrants = state.organization.data?.canManageBusinessGrants === true;
  const continuingMembers =
    members.data?.filter((member) => member.isActive && !member.suspensionAt) ?? [];
  const technicalAdministrators = continuingMembers.filter((member) => member.canAdminister);
  const grantAdministrators = continuingMembers.filter((member) => member.canManageBusinessGrants);
  const [scheduleFor, setScheduleFor] = useState<string>();
  const [readmitMember, setReadmitMember] = useState<Membership>();
  const selectedMember = members.data?.find((member) => member.userId === scheduleFor);
  const busy =
    suspend.isPending ||
    scheduleSuspension.isPending ||
    cancelSuspension.isPending ||
    readmit.isPending ||
    changeTechnicalAdministration.isPending ||
    changeBusinessGrantAuthority.isPending;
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
        <ErrorMessage
          error={
            members.error ??
            suspend.error ??
            cancelSuspension.error ??
            changeTechnicalAdministration.error ??
            changeBusinessGrantAuthority.error ??
            calendar.error
          }
        />
        {members.isPending && (
          <p role="status">{t(($) => $['organizationMembers.loadingMembers'])}</p>
        )}
        <div className="divide-y divide-border">
          {members.data?.map((member) => {
            const protectsTechnicalAdministration =
              member.canAdminister &&
              !technicalAdministrators.some(
                (administrator) => administrator.userId !== member.userId,
              );
            const protectsBusinessGrantAuthority =
              member.canManageBusinessGrants &&
              !grantAdministrators.some((administrator) => administrator.userId !== member.userId);
            const protectsMembership =
              protectsTechnicalAdministration || protectsBusinessGrantAuthority;
            return (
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
                    {member.isActive && member.canManageBusinessGrants && (
                      <span className="text-xs text-muted-foreground">
                        {t(($) => $['organizationMembers.businessGrantAuthority'])}
                      </span>
                    )}
                  </div>
                  {member.suspensionAt && zone && (
                    <p className="m-0 text-sm text-muted-foreground">
                      {t(
                        ($) =>
                          $[
                            member.isActive
                              ? 'organizationMembers.cutoffScheduled'
                              : 'organizationMembers.cutoffPassed'
                          ],
                        {
                          date: formatDateTime(member.suspensionAt, { timeZone: zone }, locale),
                          zone,
                        },
                      )}
                    </p>
                  )}
                  {member.isActive && protectsTechnicalAdministration && canAdminister && (
                    <p className="m-0 text-sm text-muted-foreground">
                      {t(($) => $['organizationMembers.protectedTechnicalAdministrator'])}
                    </p>
                  )}
                  {member.isActive && protectsBusinessGrantAuthority && (
                    <p className="m-0 text-sm text-muted-foreground">
                      {t(($) => $['organizationMembers.protectedGrantAdministrator'])}
                    </p>
                  )}
                </div>
                {member.isActive ? (
                  <div className="flex flex-wrap items-center gap-2">
                    {canAdminister && (
                      <ChangeAuthorityButton
                        name={member.displayName}
                        action={t(
                          ($) =>
                            $[
                              member.canAdminister
                                ? 'organizationMembers.removeTechnicalAdministration'
                                : 'organizationMembers.grantTechnicalAdministration'
                            ],
                        )}
                        disabled={busy || protectsTechnicalAdministration}
                        onConfirm={() => changeTechnicalAdministration.mutate(member)}
                      />
                    )}
                    {canManageBusinessGrants && (
                      <ChangeAuthorityButton
                        name={member.displayName}
                        action={t(
                          ($) =>
                            $[
                              member.canManageBusinessGrants
                                ? 'organizationMembers.removeBusinessGrantAuthority'
                                : 'organizationMembers.grantBusinessGrantAuthority'
                            ],
                        )}
                        disabled={busy || protectsBusinessGrantAuthority}
                        onConfirm={() => changeBusinessGrantAuthority.mutate(member)}
                      />
                    )}
                    {canAdminister &&
                      (member.suspensionAt ? (
                        <CancelSuspensionButton
                          disabled={busy}
                          name={member.displayName}
                          onConfirm={() => cancelSuspension.mutate(member)}
                        />
                      ) : (
                        <Button
                          variant="outline"
                          size="sm"
                          disabled={busy || !zone || protectsMembership}
                          onClick={() => {
                            scheduleSuspension.reset();
                            setScheduleFor(member.userId);
                          }}
                        >
                          {t(($) => $['organizationMembers.scheduleSuspension'])}
                        </Button>
                      ))}
                    {canAdminister && (
                      <SuspendMembershipButton
                        name={member.displayName}
                        disabled={busy || protectsMembership}
                        onConfirm={() => suspend.mutate(member)}
                      />
                    )}
                  </div>
                ) : (
                  canAdminister && (
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={busy}
                      onClick={() => {
                        readmit.reset();
                        setReadmitMember(member);
                      }}
                    >
                      {t(($) => $['organizationMembers.readmit'])}
                    </Button>
                  )
                )}
              </div>
            );
          })}
        </div>
        {selectedMember && zone && (
          <ScheduleSuspensionPanel
            member={selectedMember}
            timeZoneId={zone}
            save={scheduleSuspension}
            onClose={() => setScheduleFor(undefined)}
          />
        )}
        {readmitMember && (
          <ReadmitMembershipPanel
            member={readmitMember}
            save={readmit}
            onClose={() => setReadmitMember(undefined)}
          />
        )}
      </CardContent>
    </Card>
  );
}

function ChangeAuthorityButton({
  action,
  name,
  disabled,
  onConfirm,
}: {
  action: string;
  name: string;
  disabled: boolean;
  onConfirm: () => void;
}) {
  const { t } = useTranslation('organization');
  const { t: common } = useTranslation('common');
  const [open, setOpen] = useState(false);

  return (
    <AlertDialog open={open} onOpenChange={setOpen}>
      <AlertDialogTrigger render={<Button variant="outline" size="sm" />} disabled={disabled}>
        {action}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>{t(($) => $['organizationMembers.changeAuthority'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['organizationMembers.changeAuthorityFor'], { action, name })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>{common(($) => $['actions.cancel'])}</AlertDialogCancel>
          <AlertDialogAction
            disabled={disabled}
            onClick={() => {
              setOpen(false);
              onConfirm();
            }}
          >
            {action}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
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

function CancelSuspensionButton({
  disabled,
  name,
  onConfirm,
}: {
  disabled: boolean;
  name: string;
  onConfirm: () => void;
}) {
  const { t } = useTranslation('organization');
  const { t: common } = useTranslation('common');

  return (
    <AlertDialog>
      <AlertDialogTrigger render={<Button variant="outline" size="sm" />} disabled={disabled}>
        {t(($) => $['organizationMembers.cancelSuspension'])}
      </AlertDialogTrigger>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>
            {t(($) => $['organizationMembers.cancelSuspensionTitle'])}
          </AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['organizationMembers.cancelSuspensionConfirm'], { name })}
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel>{common(($) => $['actions.cancel'])}</AlertDialogCancel>
          <AlertDialogAction disabled={disabled} onClick={onConfirm}>
            {t(($) => $['organizationMembers.cancelSuspension'])}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
