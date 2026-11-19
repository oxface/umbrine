import { useState } from 'react';
import { FileCheckIcon } from 'lucide-react';
import { useTranslation, formatDateTime } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import type { Review } from './api';
import { ReviewCoverageReport } from './ReviewCoverageReport';
export function ReviewCoverageAttachments({
  reports,
}: {
  reports: NonNullable<Review['coverageReports']>;
}) {
  const { t } = useTranslation('performanceReviews');
  const [selected, setSelected] = useState<string | null>(null);
  const report = reports.find((x) => x.id === selected);
  if (!reports.length) return null;
  return (
    <section className="space-y-3">
      <h3>{t(($) => $.attachedCoverage)}</h3>
      {reports.map((item) => (
        <div className="flex flex-wrap items-center gap-3" key={item.id}>
          <Button
            variant="outline"
            className="h-auto min-h-11 min-w-0 max-w-full text-left whitespace-normal"
            onClick={() => setSelected(item.id)}
          >
            <FileCheckIcon aria-hidden="true" />
            <span className="min-w-0 wrap-anywhere">
              {item.attachedBy.name} · {formatDateTime(item.attachedAt)}
            </span>
          </Button>
          <Badge variant="outline">
            {t(($) => (item.isOutdated ? $.coverageOutdated : $.coverageChecked))}
          </Badge>
        </div>
      ))}
      {report && (
        <RecordPanel title={t(($) => $.attachedCoverage)} onClose={() => setSelected(null)}>
          <ReviewCoverageReport report={report.report} source={report.source} />
        </RecordPanel>
      )}
    </section>
  );
}
