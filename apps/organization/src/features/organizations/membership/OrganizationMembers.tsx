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
  const { members, suspend, scheduleSuspension, cancelSuspension, readmit } = state;
  const [scheduleFor, setScheduleFor] = useState<string>();
  const [readmitMember, setReadmitMember] = useState<Membership>();
  const selectedMember = members.data?.find((member) => member.userId === scheduleFor);
  const busy =
    suspend.isPending ||
    scheduleSuspension.isPending ||
    cancelSuspension.isPending ||
    readmit.isPending;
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
          error={members.error ?? suspend.error ?? cancelSuspension.error ?? calendar.error}
        />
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
              </div>
              {member.isActive ? (
                <div className="flex flex-wrap items-center gap-2">
                  {member.suspensionAt ? (
                    <CancelSuspensionButton
                      disabled={busy}
                      name={member.displayName}
                      onConfirm={() => cancelSuspension.mutate(member)}
                    />
                  ) : (
                    <Button
                      variant="outline"
                      size="sm"
                      disabled={busy || !zone}
                      onClick={() => {
                        scheduleSuspension.reset();
                        setScheduleFor(member.userId);
                      }}
                    >
                      {t(($) => $['organizationMembers.scheduleSuspension'])}
                    </Button>
                  )}
                  <SuspendMembershipButton
                    name={member.displayName}
                    disabled={busy}
                    onConfirm={() => suspend.mutate(member)}
                  />
                </div>
              ) : (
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
              )}
            </div>
          ))}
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
