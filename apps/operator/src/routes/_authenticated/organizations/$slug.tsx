import { createFileRoute } from '@tanstack/react-router';
import { AllowanceView } from '@/features/allowances/AllowanceView';

export const Route = createFileRoute('/_authenticated/organizations/$slug')({
  component: RouteComponent,
});

function RouteComponent() {
  const { slug } = Route.useParams();
  return <AllowanceView key={[slug].join(':')} slug={slug} />;
}
