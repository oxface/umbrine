import { ClipboardCheckIcon } from 'lucide-react';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation, formatDateTime } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { useScreeningDecision } from './useScreeningDecision';
import { ScreeningDecisionForm } from './ScreeningDecisionForm';
import { screeningOutcomeKey, type ScreeningOutcome, type ScreeningReview } from './api';
export function ScreeningDecisionPanel({
  organizationSlug,
  considerationSlug,
  blocked,
  briefVersion,
  briefSourceVersion,
}: {
  organizationSlug: string;
  considerationSlug: string;
  blocked: boolean;
  briefVersion?: string | number | bigint;
  briefSourceVersion?: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const permissions = useHiringPermissions(organizationSlug);
  const { query, record } = useScreeningDecision(organizationSlug, considerationSlug);
  const evidenceOutOfSync =
    !!query.data &&
    briefVersion !== undefined &&
    (String(query.data.version) !== String(briefVersion) ||
      query.data.sourceVersion !== briefSourceVersion);
  const decisionBlocked = blocked || evidenceOutOfSync;
  // Freeze the reviewed versions while the human writes a reason; a polling update must not silently rebase consent.
  const [review, setReview] = useState<{
    outcome: ScreeningOutcome;
    basis: ScreeningReview;
  } | null>(null);
  return (
    <section
      aria-label={t(($) => $['screening.title'])}
      className="grid gap-4 rounded-xl border border-border bg-card p-5"
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $['screening.title'])}</h2>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['screening.help'])}</p>
      <QueryContent state={query} loading={t(($) => $['cases.loading'])}>
        {(basis) => (
          <>
            <Badge variant="secondary" className="justify-self-start">
              {t(($) => $[screeningOutcomeKey(basis.decision?.outcome)])}
            </Badge>
            {basis.decision && (
              <div className="grid gap-2 text-sm">
                <p className="m-0 text-muted-foreground">
                  {basis.decision.decidedBy === account.user.id
                    ? account.user.displayName
                    : basis.decision.decidedBy}{' '}
                  · {formatDateTime(basis.decision.decidedAt)}
                </p>
                <p className="m-0 whitespace-pre-wrap wrap-break-word">{basis.decision.reason}</p>
              </div>
            )}
            {(!basis.hasSavedBrief || basis.isBriefStale || basis.isBasisChanged) && (
              <p role="status" className="m-0 text-sm text-muted-foreground">
                {t(
                  ($) =>
                    $[
                      basis.isBasisChanged
                        ? 'screening.basisChanged'
                        : basis.isBriefStale
                          ? 'screening.briefStale'
                          : 'screening.noBrief'
                    ],
                )}
              </p>
            )}
            {decisionBlocked && (
              <p role="status" className="m-0 text-sm text-muted-foreground">
                {t(($) => $[evidenceOutOfSync ? 'screening.refreshFirst' : 'screening.saveFirst'])}
              </p>
            )}
            {permissions.canDecideConsiderations && !basis.isArchived && (
              <div className="flex flex-wrap gap-3">
                {(['ProceedToInterview', 'Reject'] as const).map((outcome) => (
                  <Button
                    key={outcome}
                    variant="outline"
                    disabled={decisionBlocked || record.isPending}
                    onClick={() => {
                      record.reset();
                      setReview({ outcome, basis });
                    }}
                  >
                    <ClipboardCheckIcon aria-hidden="true" />
                    {t(($) => $[`screening.${outcome}`])}
                  </Button>
                ))}
              </div>
            )}
            {!permissions.canDecideConsiderations && (
              <p className="m-0 text-xs text-muted-foreground">
                {t(($) => $['screening.permissionNeeded'])}
              </p>
            )}
          </>
        )}
      </QueryContent>
      {review && (
        <ScreeningDecisionForm
          {...review}
          blocked={decisionBlocked}
          record={record}
          onClose={() => setReview(null)}
        />
      )}
    </section>
  );
}
