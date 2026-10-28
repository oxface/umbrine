import { useTranslation } from '@umbrine/i18n';
import { Link, useParams } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import {
  Card,
  CardHeader,
  CardDescription,
  CardContent,
  CardFooter,
} from '@umbrine/ui/components/card';
import { useAccount } from '@umbrine/auth';
import { api, ApiError, type Person } from '../api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { usePersonnelPermissions } from '../hooks/usePersonnelPermissions';
import { usePersonEditor } from '../hooks/usePersonEditor';
import { UnsavedChangesDialog } from '@umbrine/ui/components/unsaved-changes-dialog';
import { PersonAccountPanel } from '../components/PersonAccountPanel';
import { PersonHistory } from '../components/PersonHistory';

export function PersonView() {
  const { t } = useTranslation('personnel');

  const { organizationSlug, personSlug } = useParams({
    from: '/organizations/$organizationSlug/people/$personSlug',
  });
  const account = useAccount();
  const person = useQuery({
    queryKey: ['person', account.user.id, organizationSlug, personSlug],
    queryFn: () => api.person(organizationSlug, personSlug),
  });
  const { canManage, canLinkAccounts } = usePersonnelPermissions(organizationSlug);
  return (
    <div className="space-y-6">
      <Link
        to="/organizations/$organizationSlug/people"
        params={{ organizationSlug }}
        className="inline-flex text-sm text-muted-foreground hover:text-foreground"
      >
        {t(($) => $['personView.people'])}
      </Link>
      {person.isPending ? (
        <p role="status">{t(($) => $['personView.openingPerson'])}</p>
      ) : person.error ? (
        <ErrorMessage error={person.error} />
      ) : (
        <PersonEditor
          key={`${organizationSlug}:${personSlug}`}
          organizationSlug={organizationSlug}
          person={person.data!}
          canManage={canManage}
          canLinkAccounts={canLinkAccounts}
        />
      )}
    </div>
  );
}
function PersonEditor({
  organizationSlug,
  person,
  canManage,
  canLinkAccounts,
}: {
  organizationSlug: string;
  person: Person;
  canManage: boolean;
  canLinkAccounts: boolean;
}) {
  const { t } = useTranslation('personnel');

  const account = useAccount();
  // Lives above the panels so tab changes preserve the draft and in-flight autosave.
  const editor = usePersonEditor(organizationSlug, person, canManage);
  const history = useQuery({
    queryKey: ['person-history', account.user.id, organizationSlug, person.slug],
    queryFn: () => api.history(organizationSlug, person.slug),
  });
  const error = editor.save.error ?? editor.apply.error ?? editor.accountChange.error;
  const navigationGuard = (
    <UnsavedChangesDialog
      open={editor.blocker.status === 'blocked'}
      onStay={editor.blocker.reset}
      onLeave={editor.blocker.proceed}
    />
  );
  if (error instanceof ApiError && error.status === 403)
    return (
      <>
        {navigationGuard}
        <ErrorMessage error={error} />
      </>
    );
  const status = editor.save.isPending
    ? 'saving'
    : editor.save.error
      ? 'error'
      : editor.dirty
        ? 'unsaved'
        : 'saved';
  const profile = (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
      <Card>
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">
            {canManage ? t(($) => $['personView.profileDraft']) : t(($) => $['personView.profile'])}
          </h2>
          <CardDescription>
            {t(($) => $['personView.draftChangesSaveAutomaticallyApplyTheProfileTo'])}
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-5">
          <div className="space-y-2">
            <label htmlFor="person-name">{t(($) => $['personView.displayName'])}</label>
            <Input
              id="person-name"
              maxLength={200}
              value={editor.draft.displayName}
              disabled={!canManage || editor.apply.isPending || editor.accountChange.isPending}
              onChange={(event) =>
                editor.update({ ...editor.draft, displayName: event.currentTarget.value })
              }
            />
          </div>
          <div className="space-y-2">
            <label htmlFor="person-email">{t(($) => $['personView.contactEmailOptional'])}</label>
            <Input
              id="person-email"
              maxLength={254}
              value={editor.draft.contactEmail ?? ''}
              disabled={!canManage || editor.apply.isPending || editor.accountChange.isPending}
              onChange={(event) =>
                editor.update({ ...editor.draft, contactEmail: event.currentTarget.value || null })
              }
              aria-describedby="person-email-help"
            />
            <p id="person-email-help" className="m-0 text-xs text-muted-foreground">
              {t(($) => $['personView.contactEmailDoesNotLinkAnAccountOr'])}
            </p>
          </div>
          <ErrorMessage error={error} />
          {editor.save.error && (
            <div className="space-y-3">
              <Button
                variant="outline"
                onClick={() => editor.save.reset()}
                disabled={editor.save.error instanceof ApiError && editor.save.error.status === 409}
              >
                {t(($) => $['personView.retrySave'])}
              </Button>
              {editor.save.error instanceof ApiError && editor.save.error.status === 409 && (
                <p className="m-0 text-sm">
                  {t(($) => $['personView.anotherChangeWasSavedReloadThisPageTo'])}
                </p>
              )}
            </div>
          )}
        </CardContent>
        {canManage && (
          <CardFooter className="flex-wrap justify-between gap-3">
            <span className="text-xs text-muted-foreground">
              {t(($) => $['personView.applyingIsASeparateRecordedChange'])}
            </span>
            <Button
              disabled={
                editor.dirty ||
                editor.save.isPending ||
                editor.apply.isPending ||
                editor.accountChange.isPending ||
                !!editor.save.error
              }
              onClick={() => editor.apply.mutate()}
            >
              {editor.apply.isPending
                ? t(($) => $['personView.applying'])
                : t(($) => $['personView.applyProfile'])}
            </Button>
          </CardFooter>
        )}
      </Card>
      <Card role="region" aria-label={t(($) => $['personView.recordedProfile'])}>
        <CardHeader>
          <h2 className="m-0 text-base font-semibold">
            {t(($) => $['personView.recordedProfile'])}
          </h2>
          <CardDescription>{t(($) => $['personView.theLatestAppliedInformation'])}</CardDescription>
        </CardHeader>
        <CardContent>
          {editor.recorded ? (
            <dl className="m-0 space-y-4">
              <div>
                <dt className="text-xs text-muted-foreground">
                  {t(($) => $['personView.displayName'])}
                </dt>
                <dd className="m-0 break-words font-medium">{editor.recorded.displayName}</dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">
                  {t(($) => $['personView.contactEmail'])}
                </dt>
                <dd className="m-0 break-words">
                  {editor.recorded.contactEmail || t(($) => $['personView.notProvided'])}
                </dd>
              </div>
            </dl>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['personView.noProfileHasBeenAppliedYet'])}
            </p>
          )}
        </CardContent>
      </Card>
    </div>
  );
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="mb-2 text-xs font-medium uppercase tracking-widest text-muted-foreground">
            {t(($) => $['personView.personnel'])}
          </p>
          <h1 className="mb-2 break-words">
            {editor.recorded?.displayName || t(($) => $['personView.personDraft'])}
          </h1>
          <p className="mb-0 text-sm">
            {t(
              ($) =>
                $[person.linkedAccount ? 'personView.linkedStatus' : 'personView.unlinkedStatus'],
              {
                status: editor.recorded
                  ? t(($) => $['personView.registered'])
                  : t(($) => $['personView.draft']),
              },
            )}
          </p>
        </div>
        {canManage && <SaveStatus state={status} />}
      </div>
      {navigationGuard}
      <RecordTabs
        label={t(($) => $['personView.personSections'])}
        items={[
          { value: 'profile', label: t(($) => $['personView.profile']), content: profile },
          {
            value: 'account',
            label: t(($) => $['accountLink.title']),
            content: (
              <PersonAccountPanel
                organizationSlug={organizationSlug}
                person={person}
                canLink={canLinkAccounts}
                editor={editor}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['personView.history']),
            content: (
              <PersonHistory
                entries={history.data}
                pending={history.isPending}
                error={history.error}
                currentUserId={account.user.id}
                currentUserName={account.user.displayName}
              />
            ),
          },
        ]}
      />
    </div>
  );
}
