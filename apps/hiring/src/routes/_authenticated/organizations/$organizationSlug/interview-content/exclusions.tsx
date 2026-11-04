import { createFileRoute } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { InterviewContentExclusionsView } from '@/features/interview-content/library/InterviewContentExclusionsView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/interview-content/exclusions',
)({ component: View });
function View() {
  const { organizationSlug } = Route.useParams();
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-6">
      <h1>{t(($) => $['content.exclusions'])}</h1>
      <InterviewContentExclusionsView key={organizationSlug} organizationSlug={organizationSlug} />
    </div>
  );
}
