import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ParticipantList } from './ParticipantList';
import { mentoringApi } from './api';

export function MyParticipants({ organizationSlug }: { organizationSlug: string }) {
  const { user } = useAccount();
  const { t } = useTranslation('mentoring');
  const query = useQuery({
    queryKey: ['growth-my-participants', user.id, organizationSlug],
    queryFn: () => mentoringApi.mine(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="space-y-4">
      <h2>{t(($) => $.participants)}</h2>
      <p>{t(($) => $.participantsHelp)}</p>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(set) => <ParticipantList participants={set.participants} />}
      </QueryContent>
    </section>
  );
}
