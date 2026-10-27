import type { components } from '../generated/api';

export function HistoryDetails({
  details,
}: {
  details: components['schemas']['AccessHistoryDetails'];
}) {
  switch (details.kind) {
    case 'organization.created.v1':
    case 'organization.renamed.v1':
      return <span>{details.name}</span>;
    case 'organization.slug-changed.v1':
      return (
        <span>
          {details.previousSlug} → {details.slug}
        </span>
      );
    case 'invitation.created.v1':
    case 'invitation.accepted.v1':
    case 'invitation.revoked.v1':
      return <span>{details.recipientEmail}</span>;
    default:
      return null;
  }
}
