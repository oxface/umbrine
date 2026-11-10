import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { interviewsApi } from './api';
import { InterviewWorkspace } from './InterviewWorkspace';
import { InterviewSessionTools } from './InterviewSessionTools';
import { interviewClockStatus } from './interview-timing';

export function InterviewSessionView({
  organizationSlug,
  interviewSlug,
}: {
  organizationSlug: string;
  interviewSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const queryKey = ['interview', account.user.id, organizationSlug, interviewSlug];
  const query = useQuery({
    queryKey,
    queryFn: () => interviewsApi.get(organizationSlug, interviewSlug),
    refetchInterval: (query) =>
      query.state.data?.timing.status === interviewClockStatus.running ? 3000 : 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['interviews.loading'])}>
      {(record) => (
        <InterviewWorkspace
          organizationSlug={organizationSlug}
          session={record}
          tools={
            <InterviewSessionTools
              organizationSlug={organizationSlug}
              session={record}
              queryKey={queryKey}
            />
          }
        />
      )}
    </QueryContent>
  );
}
