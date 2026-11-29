import { ContextHelp } from '@umbrine/app-shell/help';
import {
  Breadcrumb,
  BreadcrumbList,
  BreadcrumbItem,
  BreadcrumbSeparator,
  BreadcrumbPage,
} from '@umbrine/ui/components/breadcrumb';
import { InterviewPublishedReports } from './InterviewPublishedReports';
import { CheckIcon, FilePenLineIcon, ListChecksIcon } from 'lucide-react';
import { InterviewReportResult } from './InterviewReportResult';
import { InterviewReportCompletions } from './InterviewReportCompletions';
import { useInterviewReportLifecycle } from './useInterviewReportLifecycle';
import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AssistantWorkspace } from '@umbrine/assistant';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { overallRatings } from './report-assessment';
import { InterviewReportConcerns } from './InterviewReportConcerns';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { HiringSaveControls } from '../../shared/HiringSaveControls';
import { InterviewReportAssistant } from './InterviewReportAssistant';
import { InterviewReportSources } from './InterviewReportSources';
import { InterviewReportFindings } from './InterviewReportFindings';
import { InterviewReportHistory } from './InterviewReportHistory';
import { useInterviewReportEditor } from './useInterviewReportEditor';
import { reportApi, type InterviewReport } from './api';

export function InterviewReportView({
  sections,
  organizationSlug,
  interviewSlug,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  interviewSlug: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['interview-report', account.user.id, organizationSlug, interviewSlug],
    queryFn: () => reportApi.get(organizationSlug, interviewSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['report.loading'])}>
      {(record) => (
        <ReportRecord sections={sections} organizationSlug={organizationSlug} initial={record} />
      )}
    </QueryContent>
  );
}
function ReportRecord({
  sections,
  organizationSlug,
  initial,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  initial: InterviewReport;
}) {
  const { t } = useTranslation('hiring');
  const editor = useInterviewReportEditor(organizationSlug, initial);
  const lifecycle = useInterviewReportLifecycle(organizationSlug, editor);
  const staged = Number(initial.interview.activityKey) > 0;
  const completed = editor.record.state === 'Completed';
  const canComplete =
    editor.editable &&
    !editor.dirty &&
    !editor.pending &&
    !editor.save.error &&
    !lifecycle.pending &&
    !!editor.values.overallRating &&
    !!editor.values.content.summary.trim();
  const definition = (
    <div className="grid min-w-0 gap-6">
      <Card>
        <CardHeader className="flex flex-row flex-wrap items-center justify-between gap-3">
          <CardTitle>{t(($) => $['report.title'])}</CardTitle>
          <HiringSaveControls
            {...editor}
            error={editor.save.error ?? editor.reload.error}
            onRetry={editor.retry}
            onDiscard={() => editor.reload.mutate()}
          />
        </CardHeader>
        <CardContent className="grid gap-6">
          <ErrorMessage error={editor.save.error ?? editor.reload.error} />
          <editor.form.Field name="overallRating">
            {(field) => (
              <FieldSelect
                label={t(($) => $['report.overallRating'])}
                disabled={!editor.editable}
                value={field.state.value ?? 'unselected'}
                options={[
                  { value: 'unselected', label: t(($) => $['report.noOpinion']) },
                  ...overallRatings.map((value) => ({
                    value,
                    label: t(($) => $[`report.rating.${value}`]),
                  })),
                ]}
                onChange={(value) =>
                  field.handleChange(overallRatings.find((rating) => rating === value) ?? null)
                }
              />
            )}
          </editor.form.Field>
          <editor.form.Field name="impressionComment">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['report.impressionComment'])}
                description={t(($) => $['report.impressionHelp'])}
                rows={3}
                maxLength={8000}
                disabled={!editor.editable}
              />
            )}
          </editor.form.Field>
          <InterviewReportConcerns
            content={editor.values.content}
            criteria={editor.record.interview.criteria}
          />
          <editor.form.Field name="content.summary">
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $['report.summary'])}
                rows={5}
                maxLength={16000}
                disabled={!editor.editable}
              />
            )}
          </editor.form.Field>
          <InterviewReportFindings editor={editor} />
        </CardContent>
      </Card>
      <InterviewReportSources editor={editor} />
    </div>
  );
  return (
    <div className="grid gap-6">
      <header className="grid gap-3">
        <Breadcrumb>
          <BreadcrumbList>
            <BreadcrumbItem>
              <Link to="/organizations/$organizationSlug/interviews" params={{ organizationSlug }}>
                {t(($) => $['interviews.title'])}
              </Link>
            </BreadcrumbItem>
            <BreadcrumbSeparator />
            <BreadcrumbItem>
              {' '}
              <Link
                to="/organizations/$organizationSlug/interviews/$interviewSlug"
                params={{ organizationSlug, interviewSlug: initial.interviewSlug }}
                className="text-sm text-muted-foreground underline"
              >
                ← {t(($) => $['report.back'])}
              </Link>
            </BreadcrumbItem>
            <BreadcrumbSeparator />
            <BreadcrumbItem>
              <BreadcrumbPage>{t(($) => $['report.assessment'])}</BreadcrumbPage>
            </BreadcrumbItem>
          </BreadcrumbList>
        </Breadcrumb>
        <div className="flex min-w-0 items-start gap-2">
          <h1 className="m-0">{initial.interview.candidateName}</h1>
          <ContextHelp
            article="hiring/assessment"
            section="publication"
            label={t(($) => $['interviews.title'])}
          />
        </div>
        <p className="m-0 text-muted-foreground">
          {initial.interview.openingName} · {t(($) => $['report.assessment'])}
        </p>
        <p className="m-0 max-w-3xl text-sm text-muted-foreground">
          {t(($) => $['report.privateHelp'])}
        </p>
        {staged && initial.interview.considerationSlug && (
          <Link
            className="text-sm underline"
            to="/organizations/$organizationSlug/considerations/$considerationSlug"
            params={{ organizationSlug, considerationSlug: initial.interview.considerationSlug }}
            search={{ tab: 'pipeline' }}
          >
            {t(($) => $['workflow.returnToStage'])}
          </Link>
        )}
      </header>
      <div className="grid gap-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['report.revision'], { number: editor.record.revision })}
          </p>
          {completed ? (
            <Button
              variant="outline"
              disabled={lifecycle.pending}
              onClick={() => lifecycle.revise.mutate()}
            >
              <FilePenLineIcon aria-hidden="true" />
              {t(($) => $['report.startRevision'])}
            </Button>
          ) : (
            <Button disabled={!canComplete} onClick={() => lifecycle.complete.mutate()}>
              <CheckIcon aria-hidden="true" />
              {t(($) => $['report.complete'])}
            </Button>
          )}
        </div>
        {!completed && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $[staged ? 'report.completeStageHelp' : 'report.completeHelp'])}
          </p>
        )}
        {!completed && editor.record.latestCompletion && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $[staged ? 'report.draftStageRevisionHelp' : 'report.draftRevisionHelp'])}
          </p>
        )}
        <ErrorMessage error={lifecycle.error} />
      </div>
      {!completed && editor.record.isSourceChanged && (
        <section role="status" className="grid gap-3 rounded-lg border border-border bg-muted p-4">
          <p className="m-0 text-sm">{t(($) => $['report.stale'])}</p>
          {!editor.sourcesReviewed && (
            <Button variant="outline" className="justify-self-start" onClick={editor.reviewSources}>
              <ListChecksIcon aria-hidden="true" />
              {t(($) => $['report.reviewSources'])}
            </Button>
          )}
        </section>
      )}
      <RecordTabs
        {...sections}
        keepMounted
        label={t(($) => $['report.title'])}
        items={[
          {
            value: 'draft',
            label: t(($) => $[completed ? 'report.completeResult' : 'report.draft']),
            content:
              completed && editor.record.latestCompletion ? (
                <InterviewReportResult
                  organizationSlug={organizationSlug}
                  interviewSlug={initial.interviewSlug}
                  completionId={editor.record.latestCompletion.id}
                  staged={staged}
                />
              ) : (
                <AssistantWorkspace
                  definitionLabel={t(($) => $['report.title'])}
                  definition={definition}
                  assistant={
                    <InterviewReportAssistant organizationSlug={organizationSlug} editor={editor} />
                  }
                />
              ),
          },
          {
            value: 'published',
            label: t(($) => $['report.publishedAssessments']),
            content: (
              <InterviewPublishedReports
                organizationSlug={organizationSlug}
                interviewSlug={initial.interviewSlug}
                staged={staged}
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $['report.history']),
            content: (
              <div className="grid gap-8">
                <InterviewReportCompletions
                  organizationSlug={organizationSlug}
                  interviewSlug={initial.interviewSlug}
                  staged={staged}
                />
                <InterviewReportHistory
                  organizationSlug={organizationSlug}
                  interviewSlug={initial.interviewSlug}
                />
              </div>
            ),
          },
        ]}
      />
    </div>
  );
}
