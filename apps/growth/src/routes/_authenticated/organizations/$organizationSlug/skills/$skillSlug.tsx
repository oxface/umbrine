import { createFileRoute } from '@tanstack/react-router';
import { SkillView } from '@/features/framework/SkillView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/skills/$skillSlug',
)({ component: View });
function View() {
  const params = Route.useParams();
  return <SkillView {...params} />;
}
