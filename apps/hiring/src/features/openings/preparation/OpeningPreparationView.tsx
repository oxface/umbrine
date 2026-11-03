import { useTranslation } from '@umbrine/i18n';
import type { Preparation } from './api';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useOpeningPreparation } from './useOpeningPreparation';
import { PreparationStatus } from './PreparationStatus';
import { OpeningTeamForm } from './OpeningTeamForm';
import { OpeningPreparationReviewForm } from './OpeningPreparationReviewForm';
export function OpeningPreparationView({
  organizationSlug,
  openingSlug,
  canMaintain,
  authoringPending,
}: {
  organizationSlug: string;
  openingSlug: string;
  canMaintain: boolean;
  authoringPending: boolean;
}) {
  const { t } = useTranslation('hiring');
  const query = useOpeningPreparation(organizationSlug, openingSlug);
  return (
    <QueryContent state={query} loading={t(($) => $['preparation.loading'])}>
      {(preparation) => (
        <section
          className="grid min-w-0 gap-6 rounded-xl border border-border bg-card p-5 sm:p-7"
          aria-label={t(($) => $['preparation.title'])}
        >
          <div className="grid gap-3">
            <h2 className="m-0 text-base font-semibold">{t(($) => $['preparation.title'])}</h2>
            <PreparationStatus preparation={preparation} />
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['preparation.advisory'])}
            </p>
          </div>
          {canMaintain ? (
            <OpeningTeamForm
              organizationSlug={organizationSlug}
              openingSlug={openingSlug}
              initial={preparation}
            />
          ) : (
            <OpeningTeamAssignments preparation={preparation} />
          )}
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $['preparation.assignmentHelp'])}
          </p>
          {preparation.lastReview?.comment && (
            <blockquote className="m-0 whitespace-pre-wrap rounded-lg bg-muted p-4 text-sm">
              {preparation.lastReview.comment}
            </blockquote>
          )}
          <OpeningPreparationReviewForm
            organizationSlug={organizationSlug}
            openingSlug={openingSlug}
            preparation={preparation}
            authoringPending={authoringPending}
          />
        </section>
      )}
    </QueryContent>
  );
}

function OpeningTeamAssignments({ preparation }: { preparation: Preparation }) {
  const { t } = useTranslation('hiring');
  const assignments = [
    { label: t(($) => $['preparation.coordinator']), person: preparation.coordinator },
    { label: t(($) => $['preparation.reviewer']), person: preparation.reviewer },
  ];
  return (
    <dl className="grid gap-3 text-sm">
      {assignments.map(({ label, person }) => (
        <div key={label}>
          <dt className="font-medium">{label}</dt>
          <dd className="m-0 mt-1 text-muted-foreground">
            {person?.displayName ?? t(($) => $['preparation.unassigned'])}
          </dd>
        </div>
      ))}
    </dl>
  );
}
