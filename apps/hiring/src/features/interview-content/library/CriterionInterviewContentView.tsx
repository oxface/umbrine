import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { api as criteriaApi } from '@/features/criteria/api';
import { InterviewContentLibraryView } from './InterviewContentLibraryView';
import { InterviewContentExclusionsView } from './InterviewContentExclusionsView';
import { InterviewContentBatchAssistant } from '../batches/InterviewContentBatchAssistant';

export function CriterionInterviewContentView({
  organizationSlug,
  criterionSlug,
}: {
  organizationSlug: string;
  criterionSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['criterion', account.user.id, organizationSlug, criterionSlug],
    queryFn: () => criteriaApi.get(organizationSlug, criterionSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/interview-content"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground"
      >
        ← {t(($) => $['content.title'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['content.loading'])}>
        {(criterion) => (
          <>
            <h1>
              {(criterion.draft ?? criterion.published)?.content.name || t(($) => $['untitled'])}
            </h1>
            <RecordTabs
              keepMounted
              label={t(($) => $['content.title'])}
              items={[
                {
                  value: 'library',
                  label: t(($) => $['content.library']),
                  content: (
                    <InterviewContentLibraryView
                      organizationSlug={organizationSlug}
                      criterionSlug={criterionSlug}
                    />
                  ),
                },
                ...(permissions.canMaintainContent
                  ? [
                      {
                        value: 'assistant',
                        label: t(($) => $['content.batch']),
                        content: (
                          <InterviewContentBatchAssistant
                            organizationSlug={organizationSlug}
                            criterionSlug={criterionSlug}
                          />
                        ),
                      },
                    ]
                  : []),
                {
                  value: 'exclusions',
                  label: t(($) => $['content.exclusions']),
                  content: (
                    <InterviewContentExclusionsView
                      organizationSlug={organizationSlug}
                      criterionSlug={criterionSlug}
                    />
                  ),
                },
              ]}
            />
          </>
        )}
      </QueryContent>
    </div>
  );
}
