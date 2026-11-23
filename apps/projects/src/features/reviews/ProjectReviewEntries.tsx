import {
  TimeEntryFilters,
  TimeEntryList,
  useTimeEntryFilters,
  type ReportingPeriodDates,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ReviewTimeEntry } from './ReviewTimeEntry';

export function ProjectReviewEntries({
  organizationSlug,
  period,
}: {
  organizationSlug: string;
  period: ReportingPeriodDates;
}) {
  const { t } = useTranslation('timeReporting');
  const filters = useTimeEntryFilters({ organizationSlug, period, own: false });
  const readError = filters.result.error;
  const canViewSelection = !(
    readError instanceof ApiError && [401, 403, 404].includes(readError.status)
  );
  const [selected, setSelected] = useState<TimeEntry>();
  const [outcome, setOutcome] = useState<'approvalSucceeded' | 'returnSucceeded'>();

  return (
    <Card size="sm" className="gap-3">
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">{t(($) => $.reviewList)}</h2>
      </CardHeader>
      <CardContent className="space-y-2">
        {outcome && (
          <p className="m-0 text-sm text-muted-foreground" role="status">
            {t(($) => $[outcome])}
          </p>
        )}
        <TimeEntryFilters filters={filters} />
        <QueryContent state={filters.result} loading={t(($) => $.reviewersLoading)}>
          {({ entries, unfiltered }) => (
            <>
              {entries.length > 0 ? (
                <TimeEntryList
                  entries={entries}
                  onOpen={(entry) => {
                    setOutcome(undefined);
                    setSelected(entry);
                  }}
                />
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(
                    ($) =>
                      $[
                        unfiltered.length || filters.span !== 'month'
                          ? 'noMatchingEntries'
                          : 'noReviews'
                      ],
                  )}
                </p>
              )}
            </>
          )}
        </QueryContent>
        {selected && canViewSelection && (
          <ReviewTimeEntry
            organizationSlug={organizationSlug}
            entry={selected}
            onClose={() => setSelected(undefined)}
            onReviewed={(action) => {
              setSelected(undefined);
              setOutcome(action === 'approve' ? 'approvalSucceeded' : 'returnSucceeded');
            }}
          />
        )}
      </CardContent>
    </Card>
  );
}
