import { Link, useParams } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { useAccount } from '@umbrine/auth';
import { api, ApiError, type Person } from '../api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { usePersonnelPermissions } from '../hooks/usePersonnelPermissions';
import { usePersonEditor } from '../hooks/usePersonEditor';
export function PersonView() {
  const { organizationSlug, personSlug } = useParams({
    from: '/organizations/$organizationSlug/people/$personSlug',
  });
  const account = useAccount();
  const person = useQuery({
    queryKey: ['person', account.user.id, organizationSlug, personSlug],
    queryFn: () => api.person(organizationSlug, personSlug),
  });
  const { canManage } = usePersonnelPermissions(organizationSlug);
  return (
    <>
      <Link to="/organizations/$organizationSlug/people" params={{ organizationSlug }}>
        ← People
      </Link>
      {person.isPending ? (
        <p role="status">Opening person…</p>
      ) : person.error ? (
        <ErrorMessage error={person.error} />
      ) : (
        <PersonEditor
          key={`${organizationSlug}:${personSlug}`}
          organizationSlug={organizationSlug}
          person={person.data!}
          canManage={canManage}
        />
      )}
    </>
  );
}
function PersonEditor({
  organizationSlug,
  person,
  canManage,
}: {
  organizationSlug: string;
  person: Person;
  canManage: boolean;
}) {
  const account = useAccount();
  const editor = usePersonEditor(organizationSlug, person, canManage);
  const history = useQuery({
    queryKey: ['person-history', account.user.id, organizationSlug, person.slug],
    queryFn: () => api.history(organizationSlug, person.slug),
  });
  const error = editor.save.error ?? editor.apply.error;
  if (error instanceof ApiError && error.status === 403) return <ErrorMessage error={error} />;
  return (
    <div className="person-editor">
      <h1>{editor.recorded?.displayName || 'Person draft'}</h1>
      <p>{editor.recorded ? 'Registered' : 'Draft'} · No application account linked</p>
      {editor.recorded && (
        <section className="profile-snapshot" aria-label="Recorded profile">
          <h2>Recorded profile</h2>
          <p>{editor.recorded.displayName}</p>
          {editor.recorded.contactEmail && <p>{editor.recorded.contactEmail}</p>}
        </section>
      )}
      <h2>{canManage ? 'Profile draft' : 'Profile'}</h2>
      <label htmlFor="person-name">Display name</label>
      <Input
        id="person-name"
        maxLength={200}
        value={editor.draft.displayName}
        disabled={!canManage || editor.apply.isPending}
        onChange={(event) =>
          editor.update({ ...editor.draft, displayName: event.currentTarget.value })
        }
      />
      <label htmlFor="person-email">Contact email (optional)</label>
      <Input
        id="person-email"
        maxLength={254}
        value={editor.draft.contactEmail ?? ''}
        disabled={!canManage || editor.apply.isPending}
        onChange={(event) =>
          editor.update({ ...editor.draft, contactEmail: event.currentTarget.value || null })
        }
      />
      <p className="note">Contact email does not link an account or send an invitation.</p>
      <ErrorMessage error={error} />
      {canManage && (
        <>
          <p role="status">
            {editor.save.isPending
              ? 'Saving draft…'
              : editor.save.error
                ? 'Draft not saved'
                : editor.dirty
                  ? 'Unsaved changes'
                  : 'Draft saved'}
          </p>
          {editor.save.error && (
            <>
              <Button
                onClick={() => editor.save.reset()}
                disabled={editor.save.error instanceof ApiError && editor.save.error.status === 409}
              >
                Retry save
              </Button>
              {editor.save.error instanceof ApiError && editor.save.error.status === 409 && (
                <p>
                  Another change was saved. Reload this page to review the latest profile; copy any
                  unsaved text first.
                </p>
              )}
            </>
          )}
          <Button
            disabled={
              editor.dirty || editor.save.isPending || editor.apply.isPending || !!editor.save.error
            }
            onClick={() => editor.apply.mutate()}
          >
            Apply profile
          </Button>
        </>
      )}
      <section>
        <h2>Person history</h2>
        <ErrorMessage error={history.error} />
        {!history.error && (
          <ol>
            {history.data?.map((entry) => (
              <li key={entry.id}>
                <strong>
                  {entry.action === 'person.created'
                    ? 'Person draft created'
                    : entry.action === 'person.draft-saved'
                      ? 'Draft saved'
                      : entry.action === 'person.profile-applied'
                        ? 'Profile applied'
                        : 'Person updated'}
                </strong>
                {('draft' in entry.details || 'profile' in entry.details) && (
                  <span className="history-profile">
                    {'draft' in entry.details
                      ? entry.details.draft.displayName || 'Untitled draft'
                      : 'profile' in entry.details
                        ? entry.details.profile.displayName
                        : ''}
                  </span>
                )}
                <small>
                  {' '}
                  ·{' '}
                  <time dateTime={entry.occurredAt}>
                    {new Date(entry.occurredAt).toLocaleString()}
                  </time>
                </small>
              </li>
            ))}
          </ol>
        )}
      </section>
    </div>
  );
}
