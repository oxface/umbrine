import { Fragment, type ReactNode } from 'react';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { SavedValue } from './SavedValue';
import { ProgressEvidence } from './ProgressEvidence';
import type { Review, Requirement } from './api';

export function AgreementDetails({
  agreement,
  renderRequirement,
  showTitle = true,
}: {
  agreement: Review['agreementRequests'][number];
  renderRequirement: (requirement: Requirement) => ReactNode;
  showTitle?: boolean;
}) {
  const { t } = useTranslation('roadmap');
  return (
    <div className="space-y-4">
      {showTitle && <h3>{agreement.scope.title}</h3>}
      <dl className="space-y-4">
        <SavedValue label={t(($) => $.activities)} value={agreement.scope.activities} />
        <SavedValue label={t(($) => $.expectations)} value={agreement.scope.evidenceExpectations} />
        <SavedValue label={t(($) => $.dueOn)} value={agreement.scope.dueOn} />
      </dl>
      {agreement.scope.requirements.map((requirement, index) => (
        <Fragment key={index}>{renderRequirement(requirement)}</Fragment>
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
      <ProgressEvidence entries={submission.progress} />
    </div>
  );
}
