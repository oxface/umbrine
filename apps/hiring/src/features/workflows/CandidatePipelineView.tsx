import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { ContextHelp } from '@umbrine/app-shell/help';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Markdown } from '@umbrine/ui/components/markdown';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { InterviewPreparationView } from '../considerations/preparation/InterviewPreparationView';
import { StartInterview } from '../interviews/CaseInterviews';
import { HireHandoffView } from './HireHandoffView';
import { PipelineActionPanel } from './PipelineActionPanel';
import { PipelineAssignments } from './PipelineAssignments';
import { WorkflowStages } from './WorkflowStages';
import { ScreeningDecisionPanel } from '../considerations/screening/ScreeningDecisionPanel';
import { StageHandoffNotes } from './StageHandoffNotes';
import {
  activityKeyFor,
  hireHandoffKey,
  openingWorkflowKey,
  pipelineKey,
  workflowsApi,
  type Pipeline,
  type PipelineAction,
} from './api';

export function CandidatePipelineView({
  organizationSlug,
  considerationSlug,
  openingSlug,
  screeningBlocked = false,
  isArchived = false,
}: {
  organizationSlug: string;
  considerationSlug: string;
  openingSlug?: string;
  screeningBlocked?: boolean;
  isArchived?: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const permissions = useHiringPermissions(organizationSlug);
  const key = pipelineKey(account.user.id, organizationSlug, considerationSlug);
  const pipeline = useQuery({
    queryKey: key,
    queryFn: async () => (await workflowsApi.pipeline(organizationSlug, considerationSlug)) ?? null,
    enabled: permissions.canViewConsiderations,
    refetchInterval: 5000,
    meta: { errorDisplay: 'inline' },
  });
  const opening = useQuery({
    queryKey: openingWorkflowKey(account.user.id, organizationSlug, openingSlug ?? ''),
    queryFn: async () =>
      openingSlug ? ((await workflowsApi.opening(organizationSlug, openingSlug)) ?? null) : null,
    enabled: !!openingSlug && pipeline.isSuccess && pipeline.data === null,
    meta: { errorDisplay: 'inline' },
  });
  const acceptPipeline = (value: Pipeline) => {
    if (value.state === 'Hired' || pipeline.data?.state === 'Hired') {
      void client.invalidateQueries({
        queryKey: hireHandoffKey(account.user.id, organizationSlug, considerationSlug),
      });
    }
    client.setQueryData(key, value);
    void client.invalidateQueries({
      queryKey: ['considerations', account.user.id, organizationSlug],
    });
  };
  const begin = useMutation({
    mutationFn: () => {
      if (!opening.data) throw new Error(t(($) => $['workflow.noTemplate']));
      return workflowsApi.begin(
        organizationSlug,
        considerationSlug,
        opening.data.template.revision,
        opening.data.version,
      );
    },
    onSuccess: acceptPipeline,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="grid gap-5">
      {permissions.canViewConsiderations && (
        <QueryContent state={pipeline} loading={t(($) => $['workflow.loading'])}>
          {(data) =>
            data ? (
              <PipelineRecord
                key={String(data.stagePosition)}
                organizationSlug={organizationSlug}
                pipeline={data}
                onSaved={acceptPipeline}
                screeningBlocked={screeningBlocked}
                isArchived={isArchived}
                canMaintain={
                  permissions.canMaintainConsiderations &&
                  permissions.canViewContent &&
                  permissions.canViewInterviewers
                }
                canManagePeople={permissions.data?.includes('personnel.people.manage') ?? false}
              />
            ) : (
              <div className="grid gap-3">
                <p className="m-0 text-sm text-muted-foreground">
                  {opening.data ? opening.data.template.name : t(($) => $['workflow.noTemplate'])}
                </p>
                <ErrorMessage error={begin.error ?? opening.error} />
                {opening.data &&
                  permissions.canMaintainConsiderations &&
                  permissions.canDecideConsiderations && (
                    <Button
                      className="justify-self-start"
                      disabled={begin.isPending}
                      onClick={() => begin.mutate()}
                    >
                      {t(($) => $['workflow.begin'])}
                    </Button>
                  )}
              </div>
            )
          }
        </QueryContent>
      )}
      {!isArchived && (
        <HireHandoffView
          organizationSlug={organizationSlug}
          considerationSlug={considerationSlug}
        />
      )}
    </section>
  );
}

function PipelineRecord({
  organizationSlug,
  pipeline,
  canMaintain,
  canManagePeople,
  onSaved,
  screeningBlocked,
  isArchived,
}: {
  organizationSlug: string;
  pipeline: Pipeline;
  canMaintain: boolean;
  canManagePeople: boolean;
  onSaved: (value: Pipeline) => void;
  screeningBlocked: boolean;
  isArchived: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const [assigning, setAssigning] = useState<Pipeline>();
  const [action, setAction] = useState<{ value: PipelineAction; snapshot: Pipeline }>();
  const [activity, setActivity] = useState<number>();
  const stagePosition = Number(pipeline.stagePosition);
  const stage = pipeline.template.stages[stagePosition];
  const helpSection =
    pipeline.state === 'Hired'
      ? 'personnel'
      : stage.kind === 'ApplicationReview'
        ? 'screening'
        : stage.kind === 'Offer'
          ? 'offer'
          : 'stages';
  const canArrange =
    canMaintain && pipeline.state === 'Active' && pipeline.coordinatorId === account.user.id;
  const activityKey = activity === undefined ? 0 : activityKeyFor(stagePosition, activity);
  const offer = pipeline.offer;
  const missingApprovers = pipeline.approversMissingAccess ?? [];
  const primaryActions: PipelineAction[] = [
    'Advance',
    'Approve',
    'SendOffer',
    'AcceptOffer',
    'ConfirmHire',
  ];
  const actions = [...pipeline.availableActions].sort(
    (left, right) => Number(primaryActions.includes(right)) - Number(primaryActions.includes(left)),
  );
  return (
    <div className="grid gap-5">
      <div className="flex flex-wrap items-center gap-3">
        <h2 className="m-0 text-lg font-semibold">{pipeline.template.name}</h2>
        <ContextHelp
          article="hiring/progression"
          section={helpSection}
          label={t(($) => $['workflow.title'])}
        />
        <Badge variant="outline">{t(($) => $[`workflow.state.${pipeline.state}`])}</Badge>
        {offer && <Badge variant="secondary">{t(($) => $[`workflow.offer.${offer}`])}</Badge>}
      </div>
      <WorkflowStages stages={pipeline.template.stages} current={stagePosition} />
      {pipeline.state === 'Hired' &&
        pipeline.coordinatorId === account.user.id &&
        (!canManagePeople || isArchived) && (
          <section
            aria-label={t(($) => $['workflow.handoff'])}
            className="grid gap-2 rounded-md border p-3"
          >
            <h3 className="m-0 text-sm font-semibold">{t(($) => $['workflow.handoff'])}</h3>
            <p className="m-0 text-sm">
              {t(
                ($) =>
                  $[
                    pipeline.employmentRecorded
                      ? 'workflow.handoffRecorded'
                      : isArchived
                        ? 'workflow.handoffRestoreRequired'
                        : pipeline.correctionPending
                          ? 'workflow.handoffCorrectionPending'
                          : 'workflow.handoffAwaitingPersonnel'
                  ],
              )}
            </p>
          </section>
        )}
      <StageHandoffNotes handoffs={pipeline.stageHandoffs} />
      {pipeline.correctionPending && (
        <p role="status" className="m-0 rounded-md border bg-muted p-3 text-sm">
          {t(($) => $['workflow.correctionPending'])}
        </p>
      )}
      {stage.kind === 'ApplicationReview' && canArrange && (
        <div className="grid gap-3">
          <Link
            className="text-sm underline"
            to="/organizations/$organizationSlug/considerations/$considerationSlug"
            params={{ organizationSlug, considerationSlug: pipeline.considerationSlug }}
            search={(previous) => ({ ...previous, tab: 'brief' })}
          >
            {t(($) => $['workflow.reviewBrief'])}
          </Link>
          <ScreeningDecisionPanel
            organizationSlug={organizationSlug}
            considerationSlug={pipeline.considerationSlug}
            blocked={screeningBlocked}
          />
        </div>
      )}
      {stage.interviews.length > 0 && (
        <Card>
          <CardHeader>
            <CardTitle>{t(($) => $['workflow.stageWork'])}</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-3">
            <p className="m-0 text-sm">
              {pipeline.reportsReady
                ? t(($) => $['workflow.feedbackReady'])
                : pipeline.assessments.length < stage.interviews.length
                  ? t(($) => $['workflow.waitingInterview'])
                  : t(($) => $['workflow.waitingFeedback'])}
              {stage.approverRoles.length > 0 && (
                <>
                  {' '}
                  ·{' '}
                  {t(($) => $['workflow.approvalCount'], {
                    approved: pipeline.currentApprovals.length,
                    required: stage.approverRoles.length,
                  })}
                </>
              )}
            </p>
            {stage.approverRoles.length > 0 && (
              <ul className="m-0 grid list-none gap-1 p-0 text-sm">
                {stage.approverRoles.map((role, index) => {
                  const userId = pipeline.assignedApprovers[index];
                  const member = pipeline.stagePeople.find((person) => person.id === userId);
                  return (
                    <li key={role} className="flex flex-wrap items-center gap-2">
                      <span>
                        {role}
                        {member && ` · ${member.name}`}
                      </span>
                      <Badge variant="outline">
                        {t(
                          ($) =>
                            $[
                              !userId
                                ? 'workflow.unassigned'
                                : pipeline.currentApprovals.includes(userId)
                                  ? 'workflow.signed'
                                  : missingApprovers.includes(userId)
                                    ? 'workflow.approverMissingAccess'
                                    : pipeline.clarificationPending
                                      ? 'workflow.clarificationRequested'
                                      : pipeline.reportsReady
                                        ? 'workflow.pendingSignoff'
                                        : 'workflow.waitingFeedback'
                            ],
                        )}
                      </Badge>
                    </li>
                  );
                })}
              </ul>
            )}
            {missingApprovers.length > 0 && (
              <p role="status" className="m-0 text-sm text-muted-foreground">
                {t(($) => $['workflow.approverAccessHelp'])}
              </p>
            )}
            {stage.interviews.map((item, index) => {
              const session = pipeline.assessments.find(
                (assignment) => Number(assignment.interviewPosition) === index,
              );
              const canOpenInterview =
                session && pipeline.openableInterviewSlugs?.includes(session.sessionSlug);
              return (
                <div
                  key={index}
                  className="flex flex-wrap items-center gap-3 rounded-md border p-3"
                >
                  <div className="mr-auto">
                    <p className="m-0 font-medium">{item.name}</p>
                    {session?.assessorIds.length ? (
                      <p className="m-0 text-sm text-muted-foreground">
                        {session.assessorIds
                          .map(
                            (id) => pipeline.stagePeople.find((person) => person.id === id)?.name,
                          )
                          .filter(Boolean)
                          .join(', ')}
                      </p>
                    ) : null}
                  </div>
                  {canOpenInterview && (
                    <Link
                      className="text-sm underline"
                      to="/organizations/$organizationSlug/interviews/$interviewSlug"
                      params={{ organizationSlug, interviewSlug: session.sessionSlug }}
                    >
                      {t(($) => $['workflow.openInterview'])}
                    </Link>
                  )}
                  {session && !canOpenInterview && (
                    <p className="m-0 text-sm text-muted-foreground">
                      {t(($) => $['workflow.interviewSharingHelp'])}
                    </p>
                  )}
                  {canArrange && !session && (
                    <Button variant="outline" size="sm" onClick={() => setActivity(index)}>
                      {t(($) => $['workflow.prepareInterview'])}
                    </Button>
                  )}
                </div>
              );
            })}
          </CardContent>
        </Card>
      )}
      <div className="flex flex-wrap gap-2">
        {actions.map((item) => (
          <Button
            key={item}
            variant={primaryActions.includes(item) ? 'default' : 'outline'}
            onClick={() => setAction({ value: item, snapshot: pipeline })}
          >
            {t(($) => $[`workflow.action.${item}`])}
          </Button>
        ))}
        {canArrange && (stage.interviews.length > 0 || stage.approverRoles.length > 0) && (
          <Button variant="outline" onClick={() => setAssigning(pipeline)}>
            {t(($) => $['workflow.assign'])}
          </Button>
        )}
      </div>
      {(pipeline.reports.length > 0 || pipeline.priorReports.length > 0) && (
        <Card>
          <CardHeader>
            <CardTitle>{t(($) => $['workflow.results'])}</CardTitle>
          </CardHeader>
          <CardContent className="grid divide-y">
            {[...pipeline.priorReports, ...pipeline.reports].map((report) => (
              <div className="py-3" key={report.publicationId}>
                <p className="m-0 font-medium">
                  {
                    pipeline.template.stages[Number(report.stagePosition)]?.interviews[
                      Number(report.interviewPosition)
                    ]?.name
                  }{' '}
                  · {t(($) => $['workflow.revision'], { revision: report.revision })}
                </p>
                {report.overallRating && (
                  <Badge variant="secondary">
                    {t(($) => $[`report.rating.${report.overallRating ?? 'Maybe'}`])}
                  </Badge>
                )}
                <Markdown>{report.summary}</Markdown>
                {!!report.findings?.length && (
                  <details>
                    <summary className="cursor-pointer text-sm">
                      {t(($) => $['workflow.criterionFindings'])}
                    </summary>
                    <ul className="m-0 grid gap-3">
                      {report.findings.map(
                        ({ criterion, level, evidence, comment, requirementGap }, index) => (
                          <li key={index}>
                            <p className="m-0 text-sm font-medium">
                              {level ? `${criterion} · ${level}` : criterion}
                            </p>
                            {evidence && <Markdown>{evidence}</Markdown>}
                            {comment && <Markdown>{comment}</Markdown>}
                            {requirementGap && <Markdown>{requirementGap}</Markdown>}
                          </li>
                        ),
                      )}
                    </ul>
                  </details>
                )}
              </div>
            ))}
          </CardContent>
        </Card>
      )}
      {pipeline.history.length > 0 && (
        <Card>
          <CardHeader>
            <CardTitle>{t(($) => $['workflow.timeline'])}</CardTitle>
          </CardHeader>
          <CardContent>
            <ol className="m-0 grid list-none gap-3 p-0">
              {pipeline.history.map((event, index) => (
                <li key={index}>
                  <p className="m-0 font-medium">
                    {pipeline.template.stages[Number(event.stagePosition)]?.name} ·{' '}
                    {t(($) => $[`workflow.action.${event.action}`])}
                  </p>
                  <p className="m-0 text-sm text-muted-foreground">
                    {new Date(event.occurredAt).toLocaleString()}
                    {event.reason && ` · ${event.reason}`}
                  </p>
                </li>
              ))}
            </ol>
          </CardContent>
        </Card>
      )}
      {assigning && (
        <PipelineAssignments
          organizationSlug={organizationSlug}
          pipeline={assigning}
          onClose={() => setAssigning(undefined)}
          onSaved={(value) => {
            onSaved(value);
            setAssigning(undefined);
          }}
        />
      )}
      {action && (
        <PipelineActionPanel
          organizationSlug={organizationSlug}
          pipeline={action.snapshot}
          action={action.value}
          onClose={() => setAction(undefined)}
          onSaved={(value) => {
            onSaved(value);
            setAction(undefined);
          }}
        />
      )}
      {activity !== undefined && (
        <RecordPanel title={stage.interviews[activity].name} onClose={() => setActivity(undefined)}>
          <div className="grid gap-6">
            <StageHandoffNotes handoffs={pipeline.stageHandoffs} />
            {pipeline.stageHandoffs.length > 0 && (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['workflow.handoffPreview'])}
              </p>
            )}
            <InterviewPreparationView
              organizationSlug={organizationSlug}
              considerationSlug={pipeline.considerationSlug}
              activityKey={activityKey}
              editable
            />
            <StartInterview
              organizationSlug={organizationSlug}
              considerationSlug={pipeline.considerationSlug}
              activityKey={activityKey}
              minimumAssessors={Number(stage.interviews[activity].requiredAssessorCount)}
            />
          </div>
        </RecordPanel>
      )}
    </div>
  );
}
