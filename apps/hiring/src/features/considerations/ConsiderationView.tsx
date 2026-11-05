import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { Card, CardHeader, CardContent } from '@umbrine/ui/components/card';
import { FormattableMarkdownField } from '@umbrine/assistant';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Badge } from '@umbrine/ui/components/badge';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { HiringArchiveButton } from '../shared/HiringArchiveButton';
import { HiringCandidateHistory } from '../shared/HiringCandidateHistory';
import { useHiringRecordEditor } from '../shared/useHiringRecordEditor';
import { useConsiderationTextFormatting } from '../shared/useHiringTextFormatting';
import { CandidateBriefView } from './brief/CandidateBriefView';
import { considerationsApi, type ConsiderationDetail } from './api';
export function ConsiderationView({
  organizationSlug,
  considerationSlug,
}: {
  organizationSlug: string;
  considerationSlug: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['consideration', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => considerationsApi.get(organizationSlug, considerationSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['cases.loading'])}>
      {(record) => <ConsiderationRecord organizationSlug={organizationSlug} initial={record} />}
    </QueryContent>
  );
}
function ConsiderationRecord({
  organizationSlug,
  initial,
}: {
  organizationSlug: string;
  initial: ConsiderationDetail;
}) {
  const account = useAccount();
  const client = useQueryClient();
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const [briefPending, setBriefPending] = useState(false);
  const formatText = useConsiderationTextFormatting(organizationSlug, initial.slug);
  const canMaintain = permissions.canMaintainConsiderations && !initial.isArchived;
  const editor = useHiringRecordEditor({
    initial,
    editable: canMaintain && !briefPending,
    queryKey: ['consideration', account.user.id, organizationSlug, initial.slug],
    historyKey: ['consideration-history', account.user.id, organizationSlug, initial.slug],
    valuesOf: (record: ConsiderationDetail) => ({ context: record.context }),
    saveRecord: (values, record) =>
      considerationsApi.save(organizationSlug, initial.slug, {
        ...values,
        expectedVersion: record.version,
      }),
    loadRecord: () => considerationsApi.get(organizationSlug, initial.slug),
    onSaved: () =>
      client.invalidateQueries({
        queryKey: ['candidate-brief', account.user.id, organizationSlug, initial.slug],
      }),
  });
  const archive = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      considerationsApi.archive(organizationSlug, initial.slug, {
        isArchived: !editor.record.isArchived,
        expectedVersion: editor.record.version,
      }),
    onSuccess: async (result) => {
      await editor.replaceFromSavedRecord(result);
      await client.invalidateQueries({
        queryKey: ['considerations', account.user.id, organizationSlug],
      });
    },
  });
  return (
    <div className="grid min-w-0 gap-6">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="grid gap-2">
          <Link
            className="text-sm text-muted-foreground"
            to="/organizations/$organizationSlug/candidates/$candidateSlug"
            params={{ organizationSlug, candidateSlug: initial.candidate.slug }}
          >
            ← {t(($) => $['candidate.profile'])}
          </Link>
          <h1 className="m-0 wrap-break-word">
            {editor.record.candidate.name || t(($) => $['candidate.untitled'])}
          </h1>
          <Link
            className="text-sm underline"
            to="/organizations/$organizationSlug/openings/$openingSlug"
            params={{ organizationSlug, openingSlug: initial.opening.slug }}
          >
            {initial.opening.name || t(($) => $['openings.untitled'])}
          </Link>
          {editor.record.isArchived && <Badge>{t(($) => $['record.archived'])}</Badge>}
        </div>
        {permissions.canMaintainConsiderations && (
          <HiringArchiveButton
            archived={editor.record.isArchived}
            disabled={editor.dirty || editor.pending || !!editor.save.error || briefPending}
            pending={archive.isPending}
            onConfirm={() => archive.mutate()}
          />
        )}
      </header>
      <ErrorMessage error={archive.error ?? permissions.error} />
      <RecordTabs
        keepMounted
        label={t(($) => $['cases.title'])}
        items={[
          {
            value: 'context',
            label: t(($) => $['cases.context']),
            content: (
              <Card>
                <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
                  <h2 className="m-0 text-base font-semibold">{t(($) => $['cases.context'])}</h2>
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
                  {briefPending && (
                    <p role="status" className="m-0 text-sm text-muted-foreground">
                      {t(($) => $['cases.briefPending'])}
                    </p>
                  )}
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $['cases.contextHelp'])}
                  </p>
                  <ErrorMessage error={editor.save.error ?? editor.reload.error} />
                  <editor.form.Field name="context.cvText">
                    {(field) => (
                      <FormattableMarkdownField
                        field={field}
                        onFormat={formatText}
                        formattingDisabled={editor.dirty || editor.pending || !!editor.save.error}
                        label={t(($) => $['cases.cv'])}
                        rows={12}
                        maxLength={250000}
                        disabled={!editor.editable}
                      />
                    )}
                  </editor.form.Field>
                  <editor.form.Field name="context.screeningNotes">
                    {(field) => (
                      <FormattableMarkdownField
                        field={field}
                        onFormat={formatText}
                        formattingDisabled={editor.dirty || editor.pending || !!editor.save.error}
                        label={t(($) => $['cases.screening'])}
                        rows={6}
                        maxLength={128000}
                        disabled={!editor.editable}
                      />
                    )}
                  </editor.form.Field>
                </CardContent>
              </Card>
            ),
          },
          {
            value: 'brief',
            label: t(($) => $['brief.title']),
            content: (
              <CandidateBriefView
                organizationSlug={organizationSlug}
                considerationSlug={initial.slug}
                editable={canMaintain}
                onPendingChange={setBriefPending}
                contextPending={editor.dirty || editor.pending || !!editor.save.error}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['history']),
            content: (
              <HiringCandidateHistory
                organizationSlug={organizationSlug}
                slug={initial.slug}
                kind="consideration"
              />
            ),
          },
        ]}
      />
    </div>
  );
}
