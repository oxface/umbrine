import { createFileRoute } from '@tanstack/react-router';
import type { LeaveFocus } from '@/features/leave/leave-links';
import { LeaveView } from '@/features/leave/LeaveView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/leave')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { absence?: string; view?: LeaveFocus['view'] } => {
    const { absence, view } = search;
    if (
      typeof absence === 'string' &&
      (view === 'own' || view === 'approval' || view === 'coverage' || view === 'cancelled')
    ) {
      return { absence, view };
    }
    return {};
  },
  component: LeavePage,
});

function LeavePage() {
  const { organizationSlug } = Route.useParams();

  const { absence, view } = Route.useSearch();
  const focus = absence && view ? { id: absence, view } : undefined;

  return (
    <LeaveView
      key={`${organizationSlug}:${focus?.view ?? ''}:${focus?.id ?? ''}`}
      organizationSlug={organizationSlug}
      focus={focus}
    />
  );
}
