import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation, english, formatDateTime } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { performanceApi, type Review } from './api';
import { ReviewMeetingAttendees } from './ReviewMeetingAttendees';
import { ReviewPreparation } from './ReviewPreparation';
import { ReviewAssessment } from './ReviewAssessment';
import { ReviewActions } from './ReviewActions';
import { reviewKey } from './query-keys';
import { ReviewFeedback } from './ReviewFeedback';
import { ReviewSources } from './ReviewSources';

const employeeOrigin = (import.meta.env.VITE_EMPLOYEE_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

export function PerformanceReviewView({
  organizationSlug,
  reviewId,
  participantId,
  resultRequested,
}: {
  organizationSlug: string;
  reviewId: string;
  participantId?: string;
  resultRequested?: boolean;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const query = useQuery({
    queryKey: reviewKey(user.id, organizationSlug, reviewId),
    queryFn: () => performanceApi.get(organizationSlug, reviewId),
    meta: { errorDisplay: 'inline' },
  });
  // QueryContent removes cached business content after a protected read fails.
  return (
    <div className="space-y-5">
      {participantId && employeeOrigin ? (
        <a
          href={`${employeeOrigin}/organizations/${encodeURIComponent(organizationSlug)}/inbox`}
          className="text-sm text-primary hover:underline"
        >
          {t(($) => $.backToInbox)}
        </a>
      ) : (
        <Link
          to="/organizations/$organizationSlug/performance-reviews"
          params={{ organizationSlug }}
          className="text-sm text-primary hover:underline"
        >
          {t(($) => $.title)}
        </Link>
      )}
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(review) => (
          <ReviewWorkspace
            key={`${user.id}:${organizationSlug}:${review.id}:${participantId ?? ''}`}
            participantId={participantId}
            resultRequested={resultRequested}
            organizationSlug={organizationSlug}
            review={review}
            userId={user.id}
          />
        )}
      </QueryContent>
    </div>
  );
}
function ReviewWorkspace({
  organizationSlug,
  review,
  userId,
  participantId,
  resultRequested,
}: {
  organizationSlug: string;
  review: Review;
  userId: string;
  participantId?: string;
  resultRequested?: boolean;
}) {
  const { t } = useTranslation('performanceReviews');
  const defaultSection = participantId
    ? 'assessments'
    : review.consolidation && (review.state === 'Closed' || resultRequested)
      ? 'result'
      : review.canPrepare
        ? 'setup'
        : review.canConsolidate
          ? 'result'
          : review.canContribute
            ? 'assessments'
            : 'progress';
  const [selection, setSelection] = useState({ defaultSection, section: defaultSection });
  const section = selection.defaultSection === defaultSection ? selection.section : defaultSection;
  const setSection = (value: string) => setSelection({ defaultSection, section: value });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex items-start gap-2">
            <h1>{review.preparation.title}</h1>
            <ContextHelp article="growth/performance-reviews" label={t(($) => $.title)} />
          </div>
          <p>{review.person.name}</p>
        </div>
        <Badge variant="secondary">{t(($) => $[review.state])}</Badge>
      </div>
      <ReviewFeedback review={review} userId={userId} onOpen={setSection} />
      <RecordTabs
        value={section}
        onValueChange={setSection}
        label={t(($) => $.title)}
        keepMounted
        items={[
          {
            value: 'progress',
            label: t(($) => $.progress),
            content: (
              <div className="space-y-5">
                <div className="grid gap-3 sm:grid-cols-2">
                  {review.stages.map((stage) => (
                    <section key={stage.key} className="rounded-lg border border-border p-4">
                      <h3>{stage.name}</h3>
                      <p className="text-sm">
                        {stage.isClosed
                          ? t(($) => $.submitted)
                          : `${stage.pending} ${t(($) => $.pending)}`}
                      </p>
                      <ul className="space-y-2 pl-0">
                        {review.participants
                          .filter((p) => p.stageKey === stage.key)
                          .map((p) => (
                            <li
                              key={p.id}
                              className="flex list-none flex-wrap justify-between gap-2 text-sm"
                            >
                              <span>
                                {p.person.name}
                                {!p.isActive && ` · ${t(($) => $.retiredParticipant)}`}
                              </span>
                              <Badge variant="outline">
                                {t(($) =>
                                  p.needsRevision
                                    ? $.needsRevision
                                    : p.submitted
                                      ? $.submitted
                                      : p.required
                                        ? $.pending
                                        : $.optional,
                                )}
                              </Badge>
                            </li>
                          ))}
                      </ul>
                    </section>
                  ))}
                </div>
                <ReviewActions
                  organizationSlug={organizationSlug}
                  review={review}
                  userId={userId}
                />
              </div>
            ),
          },
          {
            value: 'setup',
            label: t(($) => $.setup),
            content: (
              <ReviewPreparation
                organizationSlug={organizationSlug}
                review={review}
                userId={userId}
              />
            ),
          },
          ...(review.canViewMeetingAttendees
            ? [
                {
                  value: 'meeting-attendees',
                  label: t(($) => $.meetingAttendees),
                  content:
                    section === 'meeting-attendees' ? (
                      <ReviewMeetingAttendees
                        organizationSlug={organizationSlug}
                        review={review}
                        userId={userId}
                      />
                    ) : null,
                },
              ]
            : []),
          {
            value: 'assessments',
            label: t(($) => $.contributions),
            content: (
              <ReviewAssessment
                organizationSlug={organizationSlug}
                review={review}
                userId={userId}
                mode="participant"
                participantId={participantId}
              />
            ),
          },
          ...(review.consolidation
            ? [
                {
                  value: 'result',
                  label: t(($) => $.result),
                  content: (
                    <ReviewAssessment
                      organizationSlug={organizationSlug}
                      review={review}
                      userId={userId}
                      mode="consolidation"
                    />
                  ),
                },
              ]
            : []),
          {
            value: 'sources',
            label: t(($) => $.sources),
            content: (
              <ReviewSources organizationSlug={organizationSlug} userId={userId} review={review} />
            ),
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <ol className="space-y-4">
                {review.history.map((event) => (
                  <li key={event.id} className="rounded-lg border border-border p-4">
                    <div className="flex flex-wrap justify-between gap-2">
                      <span>
                        {event.actor.name} ·{' '}
                        {t(
                          ($) =>
                            $[
                              Object.hasOwn(english.performanceReviews, event.action)
                                ? (event.action as keyof typeof english.performanceReviews)
                                : 'activityUpdated'
                            ],
                        )}
                      </span>
                      <time dateTime={event.occurredAt}>{formatDateTime(event.occurredAt)}</time>
                    </div>
                    {event.reason && <p className="whitespace-pre-wrap text-sm">{event.reason}</p>}
                  </li>
                ))}
              </ol>
            ),
          },
        ]}
      />
    </div>
  );
}
