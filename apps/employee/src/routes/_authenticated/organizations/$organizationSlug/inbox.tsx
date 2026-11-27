import { createFileRoute } from '@tanstack/react-router';
import { FocusedChecklistInbox } from '@/features/inbox/FocusedChecklistInbox';
import { InboxView } from '@/features/inbox/InboxView';
import type { ChecklistInboxFocus } from '@/features/inbox/checklist-inbox-links';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/inbox')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { checklist?: ChecklistInboxFocus['process']; activity?: string } => {
    const { checklist, activity } = search;
    if (
      typeof activity === 'string' &&
      (checklist === 'onboarding' || checklist === 'offboarding')
    ) {
      return { checklist, activity };
    }

    return {};
  },
  component: InboxPage,
});

function InboxPage() {
  const { organizationSlug } = Route.useParams();
  const { checklist, activity } = Route.useSearch();

  if (checklist && activity) {
    return (
      <FocusedChecklistInbox
        key={`${organizationSlug}:${checklist}:${activity}`}
        organizationSlug={organizationSlug}
        focus={{ process: checklist, activityId: activity }}
      />
    );
  }

  return <InboxView key={organizationSlug} organizationSlug={organizationSlug} />;
}
