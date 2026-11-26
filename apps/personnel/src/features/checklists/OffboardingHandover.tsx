import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import type { ChecklistWorkspace } from './api';

export function OffboardingHandover({
  handover,
  refreshing,
  onRefresh,
}: {
  handover: NonNullable<ChecklistWorkspace['handover']>;
  refreshing: boolean;
  onRefresh: () => void;
}) {
  const { t } = useTranslation('personnel');
  const { mentees, projectReviews } = handover;
  const title = t(($) => $['offboarding.handover.title']);

  return (
    <section
      aria-label={title}
      className="grid min-w-0 gap-3 rounded-lg border border-border px-3 py-2.5"
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h3 className="m-0 text-sm font-medium">{title}</h3>
        <Button type="button" size="sm" variant="ghost" disabled={refreshing} onClick={onRefresh}>
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $['offboarding.handover.refresh'])}
        </Button>
      </div>
      {mentees.length === 0 && projectReviews.length === 0 ? (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['offboarding.handover.empty'])}
        </p>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="min-w-0">
            <h4 className="m-0 text-xs font-medium text-muted-foreground">
              {t(($) => $['offboarding.handover.mentoring'])}
            </h4>
            {mentees.length > 0 ? (
              <ul className="m-0 mt-1 list-none divide-y divide-border p-0">
                {mentees.map((mentee) => (
                  <li key={mentee.personId} className="wrap-break-word py-1.5 text-sm">
                    {mentee.displayName}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="m-0 mt-2 text-sm">{t(($) => $['offboarding.handover.noMentees'])}</p>
            )}
          </div>
          <div className="min-w-0">
            <h4 className="m-0 text-xs font-medium text-muted-foreground">
              {t(($) => $['offboarding.handover.reviews'])}
            </h4>
            {projectReviews.length > 0 ? (
              <ul className="m-0 mt-1 list-none divide-y divide-border p-0">
                {projectReviews.map((project) => (
                  <li
                    key={project.projectId}
                    className="flex flex-wrap items-center justify-between gap-x-2 gap-y-1 py-1.5 text-sm"
                  >
                    <span className="min-w-0 wrap-break-word">{project.projectName}</span>
                    <Badge variant="secondary">
                      {t(
                        ($) =>
                          $[
                            project.role === 'Primary'
                              ? 'offboarding.handover.primary'
                              : 'offboarding.handover.substitute'
                          ],
                      )}
                    </Badge>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="m-0 mt-2 text-sm">{t(($) => $['offboarding.handover.noReviews'])}</p>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
