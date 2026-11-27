import { createFileRoute } from '@tanstack/react-router';
import { FocusedChecklistInbox } from '@/features/inbox/FocusedChecklistInbox';
import { FocusedExpertInbox } from '@/features/inbox/FocusedExpertInbox';
import { InboxView } from '@/features/inbox/InboxView';
import type { ChecklistInboxFocus } from '@/features/inbox/checklist-inbox-links';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug/inbox')({
  validateSearch: (
    search: Record<string, unknown>,
  ): { checklist?: ChecklistInboxFocus['process']; activity?: string; expert?: string } => {
    const { checklist, activity, expert } = search;
    if (typeof expert === 'string' && /^[0-9a-f-]{36}$/i.test(expert)) return { expert };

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
  const { checklist, activity, expert } = Route.useSearch();

  if (expert) {
    return (
      <FocusedExpertInbox
        key={`${organizationSlug}:${expert}`}
        organizationSlug={organizationSlug}
        invitationId={expert}
      />
    );
  }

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
