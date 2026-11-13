import { BanIcon, Share2Icon } from 'lucide-react';
import { useMutation, useQueryClient, type QueryKey } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { interviewsApi, type InterviewSession } from './api';

export function InterviewSharing({
  organizationSlug,
  session,
  queryKey,
}: {
  organizationSlug: string;
  session: InterviewSession;
  queryKey: QueryKey;
}) {
  const { t } = useTranslation('hiring');
  const client = useQueryClient();
  const share = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: ({ personId, isShared }: { personId: string; isShared: boolean }) =>
      interviewsApi.share(organizationSlug, session.slug, {
        personId,
        isShared,
        expectedVersion: session.version,
      }),
    onSuccess: async (record) => {
      client.setQueryData(queryKey, record);
      await client.invalidateQueries({ queryKey: ['interview-session-history'] });
    },
  });
  return (
    <Card>
      <CardContent className="grid gap-5 pt-6">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['interviews.sharingHelp'])}</p>
        <ErrorMessage error={share.error} />
        {!session.participants.length && (
          <p className="m-0 text-sm">{t(($) => $['interviews.noParticipants'])}</p>
        )}
        {session.participants.map((person) => (
          <div
            key={person.personId}
            data-testid="interview-participant"
            className="flex flex-wrap items-center justify-between gap-4 rounded-lg border border-border p-4"
          >
            <div>
              <p className="m-0 font-medium">{person.displayName}</p>
              <p className="mt-1 mb-0 text-sm text-muted-foreground">
                {t(($) => $[person.isShared ? 'interviews.shared' : 'interviews.notShared'])}
              </p>
              {session.canManage && !person.canShare && !person.isShared && (
                <p className="mt-1 mb-0 text-xs text-muted-foreground">
                  {t(($) => $['interviews.linkRequired'])}
                </p>
              )}
            </div>
            {session.canManage && (
              <Button
                variant="outline"
                disabled={share.isPending || (!person.canShare && !person.isShared)}
                onClick={() =>
                  share.mutate({ personId: person.personId, isShared: !person.isShared })
                }
              >
                {person.isShared ? (
                  <BanIcon aria-hidden="true" />
                ) : (
                  <Share2Icon aria-hidden="true" />
                )}
                {t(($) => $[person.isShared ? 'interviews.revoke' : 'interviews.share'])}
              </Button>
            )}
          </div>
        ))}
        {share.isSuccess && (
          <p role="status" className="m-0 text-sm">
            {t(($) => $['interviews.sharingSaved'])}
          </p>
        )}
      </CardContent>
    </Card>
  );
}
