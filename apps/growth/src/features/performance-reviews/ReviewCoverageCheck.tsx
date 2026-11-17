import { useEffect, useState } from 'react';
import { SparklesIcon, EyeIcon, PaperclipIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useReviewAssistance, type ReviewAssistanceProps } from './useReviewAssistance';
import { ReviewCoverageReport } from './ReviewCoverageReport';
export function ReviewCoverageCheck(
  props: ReviewAssistanceProps & { onApplying: (value: boolean) => void },
) {
  const { t } = useTranslation('performanceReviews');
  const { onApplying } = props;
  const [open, setOpen] = useState(false);
  const { conversation, send, apply, latest, status, blocked } = useReviewAssistance(props);
  useEffect(() => {
    onApplying(apply.isPending);
    return () => onApplying(false);
  }, [apply.isPending, onApplying]);
  const report = conversation?.proposal?.coverage;
  const error = send.error ?? apply.error ?? latest.error ?? status.error;
  return (
    <section className="space-y-3 rounded-lg border border-border p-4">
      <div className="flex flex-wrap items-center gap-3">
        <Button
          variant="outline"
          disabled={blocked || send.isPending || apply.isPending || !status.data?.isConfigured}
          onClick={() => {
            setOpen(true);
            send.mutate(t(($) => $.checkCoverageInstruction));
          }}
        >
          <SparklesIcon aria-hidden="true" />
          {t(($) => $.checkCoverage)}
        </Button>
        <Badge variant="outline">
          {t(($) =>
            report
              ? conversation.isStale
                ? $.coverageOutdated
                : $.coverageChecked
              : $.coverageNotChecked,
          )}
        </Badge>
        {report && (
          <Button variant="ghost" onClick={() => setOpen(true)}>
            <EyeIcon aria-hidden="true" />
            {t(($) => $.viewCoverage)}
          </Button>
        )}
      </div>
      <div className="flex items-center gap-2">
        <p className="text-sm text-muted-foreground">{t(($) => $.coverageOptional)}</p>
        <ContextHelp
          article="growth/performance-reviews"
          section="coverage"
          label={t(($) => $.checkCoverage)}
        />
      </div>
      {status.isFetched && !status.error && !status.data?.isConfigured && (
        <p className="text-sm">{t(($) => $.coverageUnavailable)}</p>
      )}
      <ErrorMessage error={error} />
      {open && (
        <RecordPanel
          title={t(($) => $.checkCoverage)}
          onClose={() => setOpen(false)}
          busy={send.isPending || apply.isPending}
        >
          {send.isPending && <p role="status">{t(($) => $.checkingCoverage)}</p>}
          <ErrorMessage error={error} />
          {report && conversation?.coverageSource && (
            <>
              <Badge variant="outline">
                {t(($) => (conversation.isStale ? $.coverageOutdated : $.coverageChecked))}
              </Badge>
              <ReviewCoverageReport report={report} source={conversation.coverageSource} />
              {conversation.status === 'review' && (
                <>
                  <p className="text-sm text-muted-foreground">{t(($) => $.attachCoverageHelp)}</p>
                  <Button
                    variant="outline"
                    disabled={blocked || conversation.isStale || send.isPending || apply.isPending}
                    onClick={() => apply.mutate()}
                  >
                    <PaperclipIcon aria-hidden="true" />
                    {t(($) => $.attachCoverage)}
                  </Button>
                </>
              )}
            </>
          )}
        </RecordPanel>
      )}
    </section>
  );
}
