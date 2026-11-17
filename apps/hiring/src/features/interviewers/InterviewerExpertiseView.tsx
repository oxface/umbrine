import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { InterviewerExpertiseWorkspace } from './InterviewerExpertiseWorkspace';
import { interviewersApi } from './api';

export function InterviewerExpertiseView({
  organizationSlug,
  personSlug,
}: {
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const { user } = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['interviewer-expertise', user.id, organizationSlug, personSlug],
    queryFn: () => interviewersApi.getExpertise(organizationSlug, personSlug),
    refetchOnWindowFocus: false,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <Link
        to="/organizations/$organizationSlug/interviewers"
        params={{ organizationSlug }}
        className="text-sm text-primary hover:underline"
      >
        {t(($) => $['registry.title'])}
      </Link>
      <ErrorMessage error={permissions.error} />
      <QueryContent state={query} loading={t(($) => $['expertise.loading'])}>
        {(profile) => (
          <>
            <h1>{profile.displayName}</h1>
            <InterviewerExpertiseWorkspace
              organizationSlug={organizationSlug}
              profile={profile}
              editable={permissions.canMaintainInterviewers}
              onSaved={() => void query.refetch()}
            />
          </>
        )}
      </QueryContent>
    </div>
  );
}
