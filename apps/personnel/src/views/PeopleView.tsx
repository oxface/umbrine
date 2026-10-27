import { Link, useNavigate, useParams } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { api } from '../api';
import { useAccount } from '@umbrine/auth';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { usePersonnelPermissions } from '../hooks/usePersonnelPermissions';
export function PeopleView() {
  const { organizationSlug } = useParams({ from: '/organizations/$organizationSlug/people' });
  const account = useAccount();
  const navigate = useNavigate();
  const { canManage } = usePersonnelPermissions(organizationSlug);
  const people = useQuery({
    queryKey: ['people', account.user.id, organizationSlug],
    queryFn: () => api.people(organizationSlug),
  });
  const create = useMutation({
    mutationFn: () => api.create(organizationSlug, account.csrfToken),
    onSuccess: (person) =>
      navigate({
        to: '/organizations/$organizationSlug/people/$personSlug',
        params: { organizationSlug, personSlug: person.slug },
      }),
  });
  return (
    <>
      <Link to="/">← Organizations</Link>
      <h1>People</h1>
      <p>Prepare person records independently of accounts and organization invitations.</p>
      <ErrorMessage error={people.error ?? create.error} />
      {!people.error && canManage && (
        <Button disabled={create.isPending} onClick={() => create.mutate()}>
          New person draft
        </Button>
      )}
      {people.isPending && <p role="status">Loading people…</p>}
      {!people.error && people.data?.length === 0 && <p>No people recorded yet.</p>}
      {!people.error &&
        people.data?.map((person) => (
          <div className="person-row" key={person.id}>
            <Link
              to="/organizations/$organizationSlug/people/$personSlug"
              params={{ organizationSlug, personSlug: person.slug }}
            >
              {person.displayName || 'Untitled person'}
            </Link>
            <span>
              <Badge variant="secondary">{person.status}</Badge>
              {person.status !== 'Draft' && person.hasUnappliedChanges && ' · Changes pending'}
            </span>
          </div>
        ))}
    </>
  );
}
