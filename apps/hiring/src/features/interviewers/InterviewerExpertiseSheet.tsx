import { useQuery, useIsMutating } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { InterviewerExpertiseForm } from './InterviewerExpertiseForm';
import { InterviewerExpertiseHistory } from './InterviewerExpertiseHistory';
import { interviewersApi, type PoolMember } from './api';

export function InterviewerExpertiseSheet({
  organizationSlug,
  member,
  canMaintain,
  onClose,
}: {
  organizationSlug: string;
  member: PoolMember;
  canMaintain: boolean;
  onClose: () => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const guard = useUnsavedChangesController();
  const pending =
    useIsMutating({
      mutationKey: ['interviewer-expertise-save', organizationSlug, member.personSlug],
    }) > 0;
  const query = useQuery({
    queryKey: ['interviewer-expertise', account.user.id, organizationSlug, member.personSlug],
    queryFn: () => interviewersApi.getExpertise(organizationSlug, member.personSlug),
    refetchOnWindowFocus: false,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <Sheet
      open
      onOpenChange={async (open) => {
        if (!open && !pending && (await guard.confirm())) onClose();
      }}
    >
      <SheetContent
        side="responsive"
        className="gap-0 sm:data-[side=responsive]:w-[min(44rem,100vw)]"
      >
        <SheetHeader className="gap-3 p-5 pr-12">
          <SheetTitle>
            {member.displayName ?? t(($) => $['pool.unknownMember'], { id: member.personSlug })}
          </SheetTitle>
          <SheetDescription>{t(($) => $['expertise.description'])}</SheetDescription>
        </SheetHeader>
        <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-5 pb-6">
          <RecordTabs
            keepMounted
            label={t(($) => $['expertise.title'])}
            items={[
              {
                value: 'expertise',
                label: t(($) => $['expertise.title']),
                content: (
                  <QueryContent state={query} loading={t(($) => $['expertise.loading'])}>
                    {(profile) => (
                      <InterviewerExpertiseForm
                        organizationSlug={organizationSlug}
                        profile={profile}
                        editable={canMaintain && profile.isAvailable}
                        onSaved={onClose}
                      />
                    )}
                  </QueryContent>
                ),
              },
              {
                value: 'history',
                label: t(($) => $['history']),
                content: (
                  <InterviewerExpertiseHistory
                    organizationSlug={organizationSlug}
                    personSlug={member.personSlug}
                  />
                ),
              },
            ]}
          />
        </div>
      </SheetContent>
    </Sheet>
  );
}
