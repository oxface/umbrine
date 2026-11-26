import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { PersonProfilePanel } from './PersonProfilePanel';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { SaveStatus } from '@umbrine/ui/components/save-status';

import { useAccount } from '@umbrine/auth';
import { api, ApiError, type Person } from '../api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { usePersonnelPermissions } from '../usePersonnelPermissions';
import { usePersonEditor } from './usePersonEditor';
import { PersonAccountPanel } from './PersonAccountPanel';
import { ResponsibleHrPanel } from './ResponsibleHrPanel';
import { PersonHistory } from './PersonHistory';
import { PersonJobProfiles } from './PersonJobProfiles';
import { PersonSkillLevels } from './PersonSkillLevels';
import { PersonReportingLines } from '../reporting-lines/PersonReportingLines';
import { OnboardingPanel } from '../../checklists/OnboardingPanel';
import { PersonAffiliations } from '../affiliations/PersonAffiliations';
import { PersonEmployment } from '../employment/PersonEmployment';

export function PersonView({
  sections,
  organizationSlug,
  personSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  personSlug: string;
}) {
  const { t } = useTranslation('personnel');

  const account = useAccount();
  const person = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['person', account.user.id, organizationSlug, personSlug],
    queryFn: () => api.person(organizationSlug, personSlug),
  });
  const {
    canManage,
    canLinkAccounts,
    canAssignHr,
    canManageAffiliations,
    canManageReportingLines,
    canManageOnboarding,
    canMaintainOnboardingPresets,
  } = usePersonnelPermissions(organizationSlug);
  return (
    <div className="space-y-6">
      <Link
        to="/organizations/$organizationSlug/people"
        params={{ organizationSlug }}
        className="inline-flex text-sm text-muted-foreground hover:text-foreground"
      >
        {t(($) => $['personView.people'])}
      </Link>
      <QueryContent state={person} loading={t(($) => $['personView.openingPerson'])}>
        {(data) => (
          <PersonEditor
            sections={sections}
            key={`${organizationSlug}:${personSlug}`}
            organizationSlug={organizationSlug}
            person={data}
            canManage={canManage}
            canAssignHr={canAssignHr}
            canLinkAccounts={canLinkAccounts}
            canManageAffiliations={canManageAffiliations}
            canManageReportingLines={canManageReportingLines}
            canManageOnboarding={canManageOnboarding}
            canMaintainOnboardingPresets={canMaintainOnboardingPresets}
          />
        )}
      </QueryContent>
    </div>
  );
}
function PersonEditor({
  sections,
  organizationSlug,
  person,
  canManage,
  canLinkAccounts,
  canAssignHr,
  canManageAffiliations,
  canManageReportingLines,
  canManageOnboarding,
  canMaintainOnboardingPresets,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  person: Person;
  canManage: boolean;
  canLinkAccounts: boolean;
  canAssignHr: boolean;
  canManageAffiliations: boolean;
  canManageReportingLines: boolean;
  canManageOnboarding: boolean;
  canMaintainOnboardingPresets: boolean;
}) {
  const { t } = useTranslation('personnel');

  // Lives above the panels so tab changes preserve the draft and in-flight autosave.
  const editor = usePersonEditor(organizationSlug, person, canManage);
  const error = editor.save.error ?? editor.apply.error;
  const accessError = [error, editor.accountChange.error, editor.hrChange.error].find(
    (candidate) => candidate instanceof ApiError && candidate.status === 403,
  );
  if (accessError)
    return (
      <>
        <ErrorMessage error={accessError} />
      </>
    );
  const status =
    editor.save.isPending || editor.apply.isPending
      ? 'saving'
      : editor.save.error
        ? 'error'
        : editor.dirty
          ? 'unsaved'
          : 'saved';
  const statusLabel = editor.apply.isPending
    ? t(($) => $['personView.applying'])
    : status === 'saved' && editor.isApplied
      ? t(($) => $['personView.profileApplied'])
      : undefined;
  const profile = <PersonProfilePanel editor={editor} canManage={canManage} error={error} />;
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <p className="mb-2 text-xs font-medium uppercase tracking-widest text-muted-foreground">
            {t(($) => $['personView.personnel'])}
          </p>
          <div className="flex items-start gap-2">
            <h1 className="mb-2 wrap-break-word">
              {editor.recorded?.displayName || t(($) => $['personView.personDraft'])}
            </h1>
            {sections?.value === 'affiliations' ? (
              <ContextHelp
                article="personnel/affiliations"
                label={t(($) => $['affiliations.title'])}
              />
            ) : sections?.value === 'employment' ? (
              <ContextHelp
                article="personnel/people"
                section="employment"
                label={t(($) => $['employment.title'])}
              />
            ) : sections?.value === 'onboarding' ? (
              <ContextHelp article="personnel/onboarding" label={t(($) => $['onboarding.title'])} />
            ) : sections?.value === 'managers' ? (
              <ContextHelp
                article="personnel/managers"
                label={t(($) => $['reportingLines.title'])}
              />
            ) : (
              <ContextHelp
                article="personnel/people"
                section="account-links"
                label={t(($) => $['personView.people'])}
              />
            )}
          </div>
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
        {canManage && <SaveStatus state={status} label={statusLabel} />}
      </div>
      <RecordTabs
        {...sections}
        label={t(($) => $['personView.personSections'])}
        items={[
          {
            value: 'skill-levels',
            label: t(($) => $['skillLevels.title']),
            content: (
              <PersonSkillLevels organizationSlug={organizationSlug} personSlug={person.slug} />
            ),
          },
          {
            value: 'job-profiles',
            label: t(($) => $['roles.title']),
            content: (
              <PersonJobProfiles organizationSlug={organizationSlug} personSlug={person.slug} />
            ),
          },
          { value: 'profile', label: t(($) => $['personView.profile']), content: profile },
          {
            value: 'affiliations',
            label: t(($) => $['affiliations.title']),
            content: (
              <PersonAffiliations
                organizationSlug={organizationSlug}
                personSlug={person.slug}
                recorded={Boolean(editor.recorded)}
                canManage={canManageAffiliations}
              />
            ),
          },
          {
            value: 'managers',
            label: t(($) => $['reportingLines.title']),
            content: (
              <PersonReportingLines
                organizationSlug={organizationSlug}
                personSlug={person.slug}
                recorded={Boolean(editor.recorded)}
                canManage={canManageReportingLines}
              />
            ),
          },
          ...(canManageOnboarding && editor.recorded
            ? [
                {
                  value: 'onboarding',
                  label: t(($) => $['onboarding.title']),
                  content: (
                    <OnboardingPanel
                      organizationSlug={organizationSlug}
                      personSlug={person.slug}
                      canMaintainPresets={canMaintainOnboardingPresets}
                    />
                  ),
                },
              ]
            : []),
          {
            value: 'employment',
            label: t(($) => $['employment.title']),
            content: (
              <PersonEmployment organizationSlug={organizationSlug} personSlug={person.slug} />
            ),
          },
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
            value: 'responsible-hr',
            label: t(($) => $['hr.title']),
            content: (
              <ResponsibleHrPanel
                organizationSlug={organizationSlug}
                person={person}
                canAssign={canAssignHr}
                editor={editor}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['personView.history']),
            content: <PersonHistory organizationSlug={organizationSlug} personSlug={person.slug} />,
          },
        ]}
      />
    </div>
  );
}
