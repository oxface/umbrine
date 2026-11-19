import { formatDateTime, useTranslation } from '@umbrine/i18n';
import type { CaseDetail, Plan } from './api';

const actions = {
  'probation.applied': 'historyApplied',
  'probation.setup-revised': 'historyRevised',
  'probation.review-prepared': 'historyReviewPrepared',
  'probation.contributed': 'historyContributed',
  'probation.extended': 'historyExtended',
  'probation.cancelled': 'historyCancelled',
  'probation.decided': 'historyDecided',
} as const;

export function ProbationCaseHistory({ history }: { history: CaseDetail['history'] }) {
  const { t, i18n } = useTranslation('personnel');
  return (
    <section className="space-y-4">
      <h2 className="m-0">{t(($) => $['probation.history'])}</h2>
      <ol className="divide-y divide-border rounded-lg border border-border">
        {[...history].reverse().map((record) => {
          const action = actions[record.action as keyof typeof actions];
          const outcome = record.outcome;
          return (
            <li key={record.id} className="space-y-2 p-4">
              <div className="flex flex-wrap items-baseline justify-between gap-x-3">
                <strong>{action ? t(($) => $[`probation.${action}`]) : record.action}</strong>
                <span className="text-sm text-muted-foreground">
                  {record.actorName} · {formatDateTime(record.occurredAt, undefined, i18n.language)}
                </span>
              </div>
              {record.previousEndOn && record.endOn && (
                <p className="m-0">
                  {t(($) => $['probation.historyEndChange'], {
                    previous: record.previousEndOn,
                    next: record.endOn,
                  })}
                </p>
              )}
              {outcome && <p className="m-0">{t(($) => $[`probation.${outcome}`])}</p>}
              {record.note && <p className="m-0 whitespace-pre-wrap break-words">{record.note}</p>}
              {record.evidenceUrl && (
                <a
                  className="text-primary underline"
                  href={record.evidenceUrl}
                  target="_blank"
                  rel="noreferrer"
                >
                  {t(($) => $['probation.viewEvidence'])}
                </a>
              )}
              {record.setup && (
                <details>
                  <summary className="cursor-pointer text-sm">
                    {t(($) => $['probation.caseSetup'])}
                  </summary>
                  <ProbationPlanSnapshot plan={record.setup.plan} />
                  {record.setup.hrNotes && (
                    <p className="whitespace-pre-wrap">{record.setup.hrNotes}</p>
                  )}
                </details>
              )}
            </li>
          );
        })}
      </ol>
    </section>
  );
}

export function ProbationPlanSnapshot({ plan }: { plan: Plan }) {
  const { t } = useTranslation('personnel');
  const { review } = plan;
  return (
    <div className="space-y-2 py-2 text-sm">
      <p className="m-0 whitespace-pre-wrap">{plan.expectations}</p>
      {plan.checkIns.length > 0 && (
        <ul className="m-0 list-disc pl-5">
          {plan.checkIns.map((item, index) => (
            <li key={index}>
              {item.name} · {t(($) => $['probation.checkInDay'])} {item.day}
            </li>
          ))}
        </ul>
      )}
      <p className="m-0">
        {t(($) => $[`probation.${review.scope}`])}
        {review.profileSlug && ` · ${review.profileSlug} v${review.profileRevision}`}
      </p>
      <ul className="m-0 list-disc pl-5">
        {review.stages.map((stage, index) => (
          <li key={index}>
            {stage.name} · {t(($) => $[`probation.${stage.role}`])}
          </li>
        ))}
      </ul>
      <dl className="m-0 grid grid-cols-[auto_1fr] gap-x-2">
        <dt>{t(($) => $['probation.lead'])}</dt>
        <dd>{review.preparationLeadDays}</dd>
        <dt>{t(($) => $['probation.dueOffset'])}</dt>
        <dd>{review.dueOffsetDays}</dd>
      </dl>
    </div>
  );
}
