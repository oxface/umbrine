import { useState, type SubmitEvent } from 'react';
import { Link } from '@tanstack/react-router';
import { useAccount } from '../account/AccountContext';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '../components/ErrorMessage';
import { useOrganizations } from '../hooks/useOrganizations';

export function OrganizationsView() {
  const account = useAccount();
  const [name, setName] = useState('');
  const { organizations, create } = useOrganizations();

  function submit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    create.mutate(name);
  }

  return (
    <>
      <div className="page-heading">
        <div>
          <p className="eyebrow">Your workspace</p>
          <h1>Your organizations</h1>
          <p>Choose where you want to work, or start something new.</p>
        </div>
        <span className="quiet-label">{account.user.displayName}</span>
      </div>
      <div className="workspace-grid">
        <section aria-labelledby="organizations-heading">
          <h2 id="organizations-heading">Organizations</h2>
          {organizations.isPending && <p role="status">Loading organizations…</p>}
          <ErrorMessage error={organizations.error} />
          {organizations.data?.length === 0 && (
            <div className="empty-state">
              <div className="empty-symbol" aria-hidden="true">
                ▧
              </div>
              <h3>A fresh start</h3>
              <p>
                You haven’t joined an organization yet.
                <br />
                Create one to set up your workspace.
              </p>
            </div>
          )}
          <div className="organization-list">
            {organizations.data?.map((organization) => (
              <Link
                className="organization-card"
                key={organization.id}
                to="/organizations/$organizationSlug"
                params={{ organizationSlug: organization.slug }}
              >
                <span className="organization-icon">
                  {organization.name.slice(0, 1).toUpperCase()}
                </span>
                <span>
                  <strong>{organization.name}</strong>
                  <small>{organization.canAdminister ? 'Administrator' : 'Member'}</small>
                </span>
                <span className="card-arrow" aria-hidden="true">
                  ↗
                </span>
              </Link>
            ))}
          </div>
        </section>
        <aside className="panel">
          <span className="panel-number">01 / GET STARTED</span>
          <h2>Create an organization</h2>
          <p>A dedicated space for your company’s operations.</p>
          <form onSubmit={submit}>
            <label htmlFor="organization-name">Organization name</label>
            <Input
              id="organization-name"
              name="name"
              value={name}
              onChange={(event) => setName(event.target.value)}
              required
              maxLength={200}
              placeholder="e.g. Aster Studio"
              autoComplete="organization"
            />
            <ErrorMessage error={create.error} />
            <Button type="submit" disabled={create.isPending}>
              {create.isPending ? 'Creating…' : 'Create organization'}
            </Button>
          </form>
          <p className="note">
            You’ll become its administrator. You can create more than one organization with the same
            account.
          </p>
        </aside>
      </div>
    </>
  );
}
