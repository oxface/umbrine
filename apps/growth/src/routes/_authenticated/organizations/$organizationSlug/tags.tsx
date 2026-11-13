import { createFileRoute } from '@tanstack/react-router';
import { TagsView } from '@/features/framework/TagsView';
export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/tags')({
  component: View,
});
function View() {
  const { organizationSlug } = Route.useParams();
  return <TagsView key={organizationSlug} organizationSlug={organizationSlug} />;
}
