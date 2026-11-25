import { Link } from '@tanstack/react-router';
import type { ReportingPeriod } from './api';

export function ReportingPersonLink({
  organizationSlug,
  person,
}: {
  organizationSlug: string;
  person: ReportingPeriod['manager'];
}) {
  return (
    <Link
      to="/organizations/$organizationSlug/people/$personSlug"
      params={{ organizationSlug, personSlug: person.slug }}
      search={{ tab: 'managers' }}
      className="font-medium wrap-break-word text-primary underline-offset-4 hover:underline"
    >
      {person.displayName}
    </Link>
  );
}
