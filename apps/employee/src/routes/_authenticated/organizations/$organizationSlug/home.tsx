import { createFileRoute } from '@tanstack/react-router';
import { HomeView } from '@/features/home/HomeView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/home')({
  component: HomePage,
});

function HomePage() {
  const { organizationSlug } = Route.useParams();
  return <HomeView key={organizationSlug} organizationSlug={organizationSlug} />;
}
