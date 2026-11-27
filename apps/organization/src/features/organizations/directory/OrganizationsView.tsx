import { ContextHelp } from '@umbrine/app-shell/help';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { useState, type SubmitEvent } from 'react';
import { Link, Navigate } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useOrganizations } from './useOrganizations';

export function OrganizationsView({ manage }: { manage?: boolean }) {
  const { t } = useTranslation('organization');

  const account = useAccount();
  const [name, setName] = useState('');
  const [isDemo, setDemo] = useState(false);
  const { organizations, create } = useOrganizations();

  function submit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    create.mutate({ name, isDemo });
  }

  if (!manage && organizations.data?.length === 1)
    return (
      <Navigate
        to="/organizations/$organizationSlug"
        params={{ organizationSlug: organizations.data[0].slug }}
        replace
      />
    );

  return (
    <>
      <div className="page-heading">
        <div>
          <p className="eyebrow">{t(($) => $['organizationsView.yourWorkspace'])}</p>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $['organizationsView.yourOrganizations'])}</h1>
            <ContextHelp
              article="getting-started/overview"
              section="workspaces"
              label={t(($) => $['organizationsView.yourOrganizations'])}
            />
          </div>
          <p>{t(($) => $['organizationsView.chooseWhereYouWantToWorkOrStart'])}</p>
        </div>
        <span className="quiet-label">{account.user.displayName}</span>
      </div>
      <div className="workspace-grid">
        <section aria-labelledby="organizations-heading">
          <h2 id="organizations-heading">{t(($) => $['organizationsView.organizations'])}</h2>
          {organizations.isPending && (
            <p role="status">{t(($) => $['organizationsView.loadingOrganizations'])}</p>
          )}
          <ErrorMessage error={organizations.error} />
          {organizations.data?.length === 0 && (
            <div className="empty-state">
              <div className="empty-symbol" aria-hidden="true">
                ▧
              </div>
              <h3>{t(($) => $['organizationsView.aFreshStart'])}</h3>
              <p>
                {t(($) => $['organizationsView.youHavenTJoinedAnOrganizationYet'])}
                <br />
                {t(($) => $['organizationsView.createOneToSetUpYourWorkspace'])}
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
                  <small>
                    {organization.canAdminister
                      ? t(($) => $['organizationsView.administrator'])
                      : t(($) => $['organizationsView.member'])}
                  </small>
                </span>
                <span className="card-arrow" aria-hidden="true">
                  ↗
                </span>
              </Link>
            ))}
          </div>
        </section>
        <aside className="panel">
          <span className="panel-number">{t(($) => $['organizationsView.01GETSTARTED'])}</span>
          <h2>{t(($) => $['organizationsView.createAnOrganization'])}</h2>
          <p>{t(($) => $['organizationsView.aDedicatedSpaceForYourCompanySOperations'])}</p>
          <form onSubmit={submit} className="space-y-3">
            <label htmlFor="organization-name">
              {t(($) => $['organizationsView.organizationName'])}
            </label>
            <Input
              id="organization-name"
              name="name"
              value={name}
              onChange={(event) => setName(event.target.value)}
              required
              maxLength={200}
              placeholder={t(($) => $['organizationsView.eGAsterStudio'])}
              autoComplete="organization"
            />
            <label htmlFor="organization-demo" className="flex items-center gap-3 text-sm">
              <Checkbox
                id="organization-demo"
                checked={isDemo}
                onCheckedChange={setDemo}
                disabled={create.isPending}
              />
              {t(($) => $['organizationsView.createDemo'])}
            </label>
            {isDemo && (
              <p className="m-0 text-xs text-muted-foreground">
                {t(($) => $['organizationsView.demoDescription'])}
              </p>
            )}
            <ErrorMessage error={create.error} />
            <Button type="submit" disabled={create.isPending}>
              <PlusIcon aria-hidden="true" />
              {create.isPending
                ? t(($) => $['organizationsView.creating'])
                : t(($) => $['organizationsView.createOrganization'])}
            </Button>
          </form>
          <p className="note">
            {t(($) => $['organizationsView.youLlBecomeItsAdministratorYouCanCreate'])}
          </p>
        </aside>
      </div>
    </>
  );
}
