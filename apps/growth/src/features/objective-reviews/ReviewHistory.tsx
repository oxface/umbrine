import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { SavedValue } from '../roadmap/SavedValue';
import { SkillReference } from '../roadmap/SkillMapping';
import { ProgressEntries } from '../roadmap/ProgressEntries';
import type { Review, ReviewScope, ClaimDecision } from './api';

type Props = { organizationSlug: string; objectiveSlug: string; scope: ReviewScope };
export function AgreementSnapshot({
  agreement,
  ...props
}: Props & { agreement: Review['agreementRequests'][number] }) {
  const { t } = useTranslation('roadmap');
  return (
    <div className="space-y-4">
      <h3>{agreement.scope.title}</h3>
      <dl className="space-y-4">
        <SavedValue label={t(($) => $.activities)} value={agreement.scope.activities} />
        <SavedValue label={t(($) => $.expectations)} value={agreement.scope.evidenceExpectations} />
        <SavedValue label={t(($) => $.dueOn)} value={agreement.scope.dueOn} />
      </dl>
      {agreement.scope.requirements.map((requirement, index) => (
        <SkillReference
          key={index}
          organizationSlug={props.organizationSlug}
          requirement={requirement}
          sharedPersonSlug={props.scope.kind === 'shared' ? props.scope.personSlug : undefined}
          assignedObjectiveSlug={props.scope.kind === 'assigned' ? props.objectiveSlug : undefined}
        />
      ))}
    </div>
  );
}

export function ClaimSnapshot({ submission }: { submission: Review['submissions'][number] }) {
  const { t } = useTranslation('objectiveReviews');
  return (
    <div className="space-y-4">
      <p className="whitespace-pre-wrap wrap-break-word">{submission.description}</p>
      <p className="text-xs text-muted-foreground">
        {t(($) => $.recordedBy, {
          name: submission.submittedBy.displayName,
          date: formatDateTime(submission.submittedAt),
        })}
      </p>
      <ProgressEntries entries={submission.progress} editable={false} />
    </div>
  );
}

export function Findings({
  decision,
  review,
  ...props
}: Props & { decision: ClaimDecision; review: Review }) {
  const { t } = useTranslation('objectiveReviews');
  const retained = review.decisions
    .flatMap((source) => source.findings.map((finding) => ({ finding, source })))
    .filter((item) => decision.retainedFindingIds.includes(item.finding.id));
  return (
    <div className="space-y-3">
      {[...decision.findings.map((finding) => ({ finding, source: decision })), ...retained].map(
        ({ finding, source }) => (
          <div key={finding.id} className="space-y-2 rounded-lg border border-border p-3">
            <Badge variant={finding.content.outcome === 'Gap' ? 'destructive' : 'secondary'}>
              {t(($) => $[finding.content.outcome])}
            </Badge>
            {finding.content.requirement ? (
              <SkillReference
                organizationSlug={props.organizationSlug}
                requirement={finding.content.requirement}
                sharedPersonSlug={
                  props.scope.kind === 'shared' ? props.scope.personSlug : undefined
                }
                assignedObjectiveSlug={
                  props.scope.kind === 'assigned' ? props.objectiveSlug : undefined
                }
              />
            ) : (
              <p className="font-medium">{finding.content.customRequirement}</p>
            )}
            <p className="whitespace-pre-wrap wrap-break-word">{finding.content.explanation}</p>
            <p className="text-xs text-muted-foreground">
              {t(($) => $.recordedBy, {
                name: source.decidedBy.displayName,
                date: formatDateTime(source.decidedAt),
              })}
            </p>
            {!!finding.content.evidenceKeys.length && (
              <p className="text-xs text-muted-foreground">
                {t(($) => $.evidence)}:{' '}
                {review.submissions
                  .find((submission) => submission.id === source.submissionId)
                  ?.progress.flatMap((entry) =>
                    entry.evidence.map((evidence, index) => ({
                      key: `${entry.key}:${index}`,
                      label: `${evidence.label || entry.notes} · ${entry.recordedOn}`,
                    })),
                  )
                  .filter((evidence) => finding.content.evidenceKeys.includes(evidence.key))
                  .map((evidence) => evidence.label)
                  .join(', ')}
              </p>
            )}
          </div>
        ),
      )}
    </div>
  );
}

export function ReviewHistory({ review, ...props }: Props & { review: Review }) {
  const { t } = useTranslation('objectiveReviews');
  return (
    <details className="rounded-lg border border-border p-4">
      <summary className="cursor-pointer font-medium">{t(($) => $.history)}</summary>
      <div className="mt-4 space-y-6">
        {review.agreementRequests.map((request) => (
          <section key={request.id} className="space-y-3">
            <p className="text-sm text-muted-foreground">
              {t(($) => $.recordedBy, {
                name: request.requestedBy.displayName,
                date: formatDateTime(request.requestedAt),
              })}
            </p>
            <AgreementSnapshot {...props} agreement={request} />
            {review.agreementDecisions
              .filter((decision) => decision.requestId === request.id)
              .map((decision) => (
                <div key={decision.id} className="space-y-2 border-l-2 border-border pl-3">
                  <Badge variant="secondary">
                    {t(($) => (decision.isAgreed ? $.Agreed : $.AgreementReturned))}
                  </Badge>
                  <p className="whitespace-pre-wrap wrap-break-word">{decision.explanation}</p>
                  <p className="text-xs text-muted-foreground">
                    {t(($) => $.recordedBy, {
                      name: decision.decidedBy.displayName,
                      date: formatDateTime(decision.decidedAt),
                    })}
                  </p>
                </div>
              ))}
          </section>
        ))}
        {review.submissions.map((submission) => (
          <section key={submission.id} className="space-y-3 border-t border-border pt-4">
            <h3>{t(($) => $.submittedClaim)}</h3>
            <ClaimSnapshot submission={submission} />
            {review.decisions
              .filter((decision) => decision.submissionId === submission.id)
              .map((decision) => (
                <div key={decision.id} className="space-y-3 border-l-2 border-border pl-3">
                  <Badge variant="secondary">
                    {t(($) => (decision.isAccepted ? $.Accepted : $.ClaimReturned))}
                  </Badge>
                  <p className="whitespace-pre-wrap wrap-break-word">{decision.explanation}</p>
                  <p className="text-xs text-muted-foreground">
                    {t(($) => $.recordedBy, {
                      name: decision.decidedBy.displayName,
                      date: formatDateTime(decision.decidedAt),
                    })}
                  </p>
                  <Findings {...props} review={review} decision={decision} />
                </div>
              ))}
          </section>
        ))}
      </div>
    </details>
  );
}
