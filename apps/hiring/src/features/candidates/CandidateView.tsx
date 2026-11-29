import { Link } from '@tanstack/react-router';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Badge } from '@umbrine/ui/components/badge';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { HiringArchiveButton } from '../shared/HiringArchiveButton';
import { HiringCandidateHistory } from '../shared/HiringCandidateHistory';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { ConsiderationsList } from '../considerations/ConsiderationsList';
import { StartConsideration } from './StartConsideration';
import { CandidateIdentityMatches } from './CandidateIdentityMatches';
import { CandidateSourcesEditor } from './CandidateSourcesEditor';
import { candidatesApi, type CandidateDetail } from './api';
export function CandidateView({
  sections,
  organizationSlug,
  candidateSlug,
  initialTab,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  candidateSlug: string;
  initialTab?: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['candidate', account.user.id, organizationSlug, candidateSlug],
    queryFn: () => candidatesApi.get(organizationSlug, candidateSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <Link
        to="/organizations/$organizationSlug/candidates"
        params={{ organizationSlug }}
        className="text-sm text-muted-foreground"
      >
        ← {t(($) => $['candidate.title'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['candidate.loading'])}>
        {(record) => (
          <CandidateRecord
            sections={sections}
            organizationSlug={organizationSlug}
            initial={record}
            initialTab={initialTab}
          />
        )}
      </QueryContent>
    </div>
  );
}
function CandidateRecord({
  sections,
  organizationSlug,
  initial,
  initialTab,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  initial: CandidateDetail;
  initialTab?: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const client = useQueryClient();
  const permissions = useHiringPermissions(organizationSlug);
  const editor = useHiringRecordEditor({
    initial,
    editable: permissions.canMaintainCandidates && !initial.isArchived,
    queryKey: ['candidate', account.user.id, organizationSlug, initial.slug],
    historyKey: ['candidate-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: CandidateDetail) => ({ profile: record.profile }),
    saveRecord: (values, record) =>
      candidatesApi.save(organizationSlug, initial.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => candidatesApi.get(organizationSlug, initial.slug),
    onSaved: () =>
      client.invalidateQueries({ queryKey: ['candidates', account.user.id, organizationSlug] }),
  });
  const archive = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      candidatesApi.archive(organizationSlug, initial.slug, {
        isArchived: !editor.record.isArchived,
        expectedVersion: editor.record.version,
      }),
    onSuccess: (result) => editor.replaceFromSavedRecord(result),
  });
  return (
    <div className="grid min-w-0 gap-6">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="mb-2 wrap-break-word">
            {editor.values.profile.name || t(($) => $['candidate.untitled'])}
          </h1>
          {editor.record.isArchived && <Badge>{t(($) => $['record.archived'])}</Badge>}
        </div>
        {permissions.canMaintainCandidates && (
          <HiringArchiveButton
            archived={editor.record.isArchived}
            pending={archive.isPending}
            disabled={editor.dirty || editor.pending || !!editor.save.error}
            onConfirm={() => archive.mutate()}
          />
        )}
      </header>
      <ErrorMessage error={archive.error ?? permissions.error} />
      <RecordTabs
        {...sections}
        defaultValue={initialTab}
        keepMounted
        label={t(($) => $['candidate.title'])}
        items={[
          {
            value: 'profile',
            label: t(($) => $['candidate.profile']),
            content: (
              <Card>
                <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
                  <h2 className="m-0 text-base font-semibold">
                    {t(($) => $['candidate.profile'])}
                  </h2>
                  {editor.editable && (
                    <HiringSaveControls
                      {...editor}
                      error={editor.save.error ?? editor.reload.error}
                      onRetry={editor.retry}
                      onDiscard={() => editor.reload.mutate()}
                    />
                  )}
                </CardHeader>
                <CardContent className="grid gap-6">
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $['candidate.profileHelp'])}
                  </p>
                  <ErrorMessage error={editor.save.error ?? editor.reload.error} />
                  <editor.form.Field name="profile.name">
                    {(field) => (
                      <FormTextField
                        field={field}
                        label={t(($) => $['candidate.name'])}
                        disabled={!editor.editable}
                        maxLength={200}
                      />
                    )}
                  </editor.form.Field>
                  <editor.form.Field name="profile.email">
                    {(field) => (
                      <FormTextField
                        field={field}
                        label={t(($) => $['candidate.email'])}
                        disabled={!editor.editable}
                        maxLength={320}
                      />
                    )}
                  </editor.form.Field>
                  <editor.form.Field name="profile.externalSystem">
                    {(field) => (
                      <FormTextField
                        field={field}
                        label={t(($) => $['candidate.externalSystem'])}
                        disabled={!editor.editable}
                        maxLength={100}
                      />
                    )}
                  </editor.form.Field>
                  <editor.form.Field name="profile.externalReference">
                    {(field) => (
                      <FormTextField
                        field={field}
                        label={t(($) => $['candidate.external'])}
                        disabled={!editor.editable}
                        maxLength={2000}
                      />
                    )}
                  </editor.form.Field>
                  <CandidateIdentityMatches
                    organizationSlug={organizationSlug}
                    identity={editor.values.profile}
                    excludeSlug={initial.slug}
                  />
                </CardContent>
              </Card>
            ),
          },
          {
            value: 'sources',
            label: t(($) => $['candidate.sources']),
            content: (
              <CandidateSourcesEditor
                organizationSlug={organizationSlug}
                initial={editor.record}
                editable={editor.editable && !editor.dirty && !editor.pending}
              />
            ),
          },
          {
            value: 'openings',
            label: t(($) => $['cases.title']),
            content: (
              <div className="grid gap-6">
                {permissions.canMaintainConsiderations && !editor.record.isArchived && (
                  <StartConsideration
                    organizationSlug={organizationSlug}
                    candidateSlug={initial.slug}
                    disabled={editor.dirty || editor.pending}
                  />
                )}
                <ConsiderationsList
                  organizationSlug={organizationSlug}
                  candidateSlug={initial.slug}
                />
              </div>
            ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <HiringCandidateHistory
                organizationSlug={organizationSlug}
                slug={initial.slug}
                kind="candidate"
              />
            ),
          },
        ]}
      />
    </div>
  );
}
