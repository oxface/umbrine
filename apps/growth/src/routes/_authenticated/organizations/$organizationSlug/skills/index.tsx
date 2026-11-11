import { createFileRoute } from '@tanstack/react-router';
import { SkillsView } from '@/features/framework/SkillsView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/skills/')({
  component: View,
});
function View() {
  const { organizationSlug } = Route.useParams();
  return <SkillsView organizationSlug={organizationSlug} />;
}
