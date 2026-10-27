import { Link, useParams } from '@tanstack/react-router';
import { ApiError } from '../api';
import { useAccount } from '@umbrine/auth';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { BusinessGrantsPanel } from '../components/BusinessGrantsPanel';
import { HistoryDetails } from '../components/HistoryDetails';
import { InvitationsPanel } from '../components/InvitationsPanel';
import { OrganizationAddressForm } from '../components/OrganizationAddressForm';
import { useOrganization } from '../hooks/useOrganization';

function formName(form: HTMLFormElement) {
  const name = new FormData(form).get('name');
  return typeof name === 'string' ? name : '';
}

const actions: Record<string, string> = {
  'business-permission.changed': 'Business permission changed',
  'organization.created': 'Organization created',
  'organization.renamed': 'Organization name updated',
  'organization.slug-changed': 'Organization address changed',
  'invitation.created': 'Invitation created',
  'invitation.accepted': 'Invitation accepted',
  'invitation.revoked': 'Invitation revoked',
  'membership.created': 'Membership created',
  'membership.suspended': 'Membership suspended',
};

export function OrganizationView() {
  const { organizationSlug } = useParams({ from: '/organizations/$organizationSlug' });
  return <OrganizationDetails key={organizationSlug} organizationSlug={organizationSlug} />;
}

function OrganizationDetails({ organizationSlug }: { organizationSlug: string }) {
  const account = useAccount();
  const { organization, members, history, rename, changeSlug, suspend } =
    useOrganization(organizationSlug);

  if (organization.isPending) return <p role="status">Opening organization…</p>;
  if (organization.error)
    return (
      <>
        <Link to="/" className="back-link">
          ← Your organizations
        </Link>
        <ErrorMessage error={organization.error} />
      </>
    );
  const data = organization.data!;
  return (
    <>
      <Link to="/" className="back-link">
        ← Your organizations
      </Link>
      <div className="page-heading">
        <div>
          <p className="eyebrow">Organization</p>
          <h1>{data.name}</h1>
          <p>Your organization’s home in Umbrine.</p>
        </div>
        <Badge variant="secondary">{data.canAdminister ? 'Administrator' : 'Member'}</Badge>
      </div>
      {import.meta.env.VITE_PERSONNEL_ORIGIN && (
        <a
          href={`${import.meta.env.VITE_PERSONNEL_ORIGIN}/organizations/${encodeURIComponent(data.slug)}/people`}
        >
          Open Personnel ↗
        </a>
      )}
      <div className="workspace-grid">
        <section>
          <div className="panel profile-panel">
            <h2>Organization details</h2>
            {data.canAdminister ? (
              <form
                key={`${organizationSlug}:${data.version}`}
                onSubmit={(event) => {
                  event.preventDefault();
                  rename.mutate(formName(event.currentTarget));
                }}
              >
                <label htmlFor="name">Organization name</label>
                <Input id="name" name="name" defaultValue={data.name} required maxLength={200} />
                <ErrorMessage error={rename.error} />
                <div className="form-actions">
                  <Button type="submit" disabled={rename.isPending}>
                    {rename.isPending ? 'Saving…' : 'Save changes'}
                  </Button>
                  {rename.error instanceof ApiError && rename.error.status === 409 && (
                    <Button
                      variant="link"
                      className="text-button"
                      type="button"
                      onClick={() => organization.refetch()}
                    >
                      Refresh details
                    </Button>
                  )}
                  {rename.isSuccess && (
                    <span role="status" className="saved">
                      Changes saved
                    </span>
                  )}
                </div>
              </form>
            ) : (
              <p>{data.name}</p>
            )}
            {data.canAdminister && (
              <OrganizationAddressForm
                key={`address:${data.id}:${data.version}`}
                slug={data.slug}
                pending={changeSlug.isPending}
                error={changeSlug.error}
                onSubmit={(slug) => changeSlug.mutate(slug)}
                onRefresh={() => organization.refetch()}
              />
            )}
          </div>
          {data.canManageBusinessGrants && (
            <BusinessGrantsPanel organizationSlug={organizationSlug} />
          )}
          {data.canAdminister && <InvitationsPanel organizationSlug={organizationSlug} />}
          {data.canAdminister && (
            <section className="members">
              <h2>Members</h2>
              <ErrorMessage error={members.error} />
              <ErrorMessage error={suspend.error} />
              {members.data?.map((member) => (
                <div className="member" key={member.userId}>
                  <span className="avatar">{member.displayName.slice(0, 1).toUpperCase()}</span>
                  <div>
                    <strong>
                      {member.displayName}
                      {member.userId === account.user.id && <span className="you"> (you)</span>}
                    </strong>
                    <small>
                      {member.isActive
                        ? member.canAdminister
                          ? 'Administrator'
                          : 'Member'
                        : 'Suspended'}
                      {member.canManageBusinessGrants ? ' · Business grant authority' : ''}
                    </small>
                  </div>
                  {member.isActive && (
                    <Button
                      variant="link"
                      className="text-button danger"
                      disabled={suspend.isPending}
                      onClick={() => {
                        if (
                          window.confirm(
                            `Suspend ${member.displayName}’s membership? They will lose access to this organization.`,
                          )
                        )
                          suspend.mutate(member);
                      }}
                    >
                      Suspend
                    </Button>
                  )}
                </div>
              ))}
            </section>
          )}
        </section>
        {data.canAdminister && (
          <aside className="panel history">
            <span className="panel-number">ORGANIZATION HISTORY</span>
            <h2>Recent activity</h2>
            <p>A record of changes to this workspace.</p>
            <ErrorMessage error={history.error} />
            <ol>
              {history.data?.map((entry) => (
                <li key={entry.id}>
                  <strong>{actions[entry.action] ?? 'Organization updated'}</strong>
                  <HistoryDetails details={entry.details} />
                  <small>
                    {members.data?.find((member) => member.userId === entry.actorId)?.displayName ??
                      'Organization member'}{' '}
                    ·{' '}
                    <time dateTime={entry.occurredAt}>
                      {new Date(entry.occurredAt).toLocaleString()}
                    </time>
                  </small>
                </li>
              ))}
            </ol>
          </aside>
        )}
      </div>
    </>
  );
}
