import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import {
  ArrowUpRightIcon,
  CalendarPlusIcon,
  ClipboardCheckIcon,
  MessageSquarePlusIcon,
  PencilIcon,
  XIcon,
} from 'lucide-react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { probationApi, type CaseDetail } from './api';
import { ProbationActionPanel, type CaseAction } from './ProbationActionPanel';
import { ProbationCaseHistory, ProbationPlanSnapshot } from './ProbationCaseHistory';
import { ProbationSetupPanel } from './ProbationSetupPanel';
import { useCaseMutation } from './useCaseMutation';
import { useProbationQueries } from './useProbationQueries';

export function ProbationCaseView({
  organizationSlug,
  caseId,
}: {
  organizationSlug: string;
  caseId: string;
}) {
  const { t } = useTranslation('personnel');
  const { caseDetail } = useProbationQueries(organizationSlug);
  const query = useQuery({
    queryKey: caseDetail(caseId),
    queryFn: () => probationApi.getCase(organizationSlug, caseId),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-5">
      <Link to="/organizations/$organizationSlug/probation" params={{ organizationSlug }}>
        {t(($) => $['probation.back'])}
      </Link>
      <QueryContent state={query} loading={t(($) => $['probation.loadCase'])}>
        {(detail) => <CaseContent organizationSlug={organizationSlug} detail={detail} />}
      </QueryContent>
    </div>
  );
}

function CaseContent({
  organizationSlug,
  detail,
}: {
  organizationSlug: string;
  detail: CaseDetail;
}) {
  const { t } = useTranslation('personnel');
  const [panel, setPanel] = useState<CaseAction | 'setup' | null>(null);
  const item = detail.case;
  const hr = detail.hr;
  const prepare = useCaseMutation(organizationSlug, item.id, () =>
    probationApi.prepareReview(organizationSlug, item.id, detail.version),
  );
  const reviewHref = detail.reviewId
    ? `${(import.meta.env.VITE_GROWTH_ORIGIN ?? '').replace(/\/+$/, '')}/organizations/${encodeURIComponent(organizationSlug)}/performance-reviews/${detail.reviewId}`
    : undefined;
  const status = detail.awaitingPersonnelDecision
    ? 'awaitingDecision'
    : (item.outcome ?? item.state);
  const canSubmitPanel =
    panel === 'setup'
      ? hr?.canEditSetup
      : panel === 'contribute'
        ? detail.canContribute
        : panel === 'extension'
          ? hr?.canExtend
          : panel === 'cancel'
            ? hr?.canCancel
            : panel === 'decide' && hr?.canDecide;

  return (
    <div className="space-y-7">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-2">
          <div className="flex items-start gap-2">
            <h1 className="m-0">
              {item.isOwnCase
                ? t(($) => $['probation.myProbation'])
                : t(($) => $['probation.caseTitle'], { name: item.personName })}
            </h1>
            <ContextHelp article="personnel/probation" label={t(($) => $['probation.title'])} />
          </div>
          <Badge variant="secondary">{t(($) => $[`probation.${status}`])}</Badge>
        </div>
        <div className="flex flex-wrap gap-2">
          {reviewHref && (
            <a
              href={reviewHref}
              className={buttonVariants({ variant: hr?.canDecide ? 'outline' : 'default' })}
            >
              <ArrowUpRightIcon aria-hidden="true" />
              {t(($) => $['probation.openReview'])}
            </a>
          )}
          {hr?.canDecide && (
            <Button onClick={() => setPanel('decide')}>
              <ClipboardCheckIcon aria-hidden="true" />
              {t(($) => $['probation.decide'])}
            </Button>
          )}
        </div>
      </header>

      <dl className="grid grid-cols-2 gap-4 rounded-lg border border-border p-4 sm:grid-cols-4">
        <div>
          <dt className="text-sm text-muted-foreground">{t(($) => $['probation.start'])}</dt>
          <dd>{item.startOn}</dd>
        </div>
        <div>
          <dt className="text-sm text-muted-foreground">{t(($) => $['probation.end'])}</dt>
          <dd>{item.endOn}</dd>
        </div>
        {detail.originalEndOn !== item.endOn && (
          <div>
            <dt className="text-sm text-muted-foreground">
              {t(($) => $['probation.originalEnd'])}
            </dt>
            <dd>{detail.originalEndOn}</dd>
          </div>
        )}
        {detail.mentorName && (
          <div>
            <dt className="text-sm text-muted-foreground">{t(($) => $['probation.mentor'])}</dt>
            <dd>{detail.mentorName}</dd>
          </div>
        )}
      </dl>

      <div className="grid gap-5 md:grid-cols-2">
        <section className="min-w-0 space-y-3">
          <h2 className="m-0">{t(($) => $['probation.expectations'])}</h2>
          <p className="m-0 whitespace-pre-wrap break-words">{detail.expectations}</p>
        </section>
        <section className="space-y-3">
          <h2 className="m-0">{t(($) => $['probation.checkIns'])}</h2>
          {detail.checkIns.length > 0 ? (
            <ul className="divide-y divide-border rounded-lg border border-border">
              {detail.checkIns.map((checkIn, index) => (
                <li key={index} className="flex flex-wrap justify-between gap-2 p-3">
                  <span>{checkIn.name}</span>
                  <time dateTime={checkIn.on}>{checkIn.on}</time>
                </li>
              ))}
            </ul>
          ) : (
            <p>{t(($) => $['probation.noCheckIns'])}</p>
          )}
        </section>
      </div>

      {hr && (
        <section className="space-y-4 rounded-lg border border-border p-4">
          <header className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="m-0">{t(($) => $['probation.caseSetup'])}</h2>
            {hr.canEditSetup && (
              <Button variant="outline" onClick={() => setPanel('setup')}>
                <PencilIcon aria-hidden="true" />
                {t(($) => $['probation.editSetup'])}
              </Button>
            )}
          </header>
          <div className="space-y-2">
            <p className="m-0">
              <strong>{t(($) => $['probation.appliedPreset'])}</strong>
              {' · '}
              {t(($) => $['probation.presetRevision'], {
                name: hr.appliedPreset.settings.name,
                version: hr.appliedPreset.version,
              })}
            </p>
            <details>
              <summary className="cursor-pointer text-sm">
                {t(($) => $['probation.originalSettings'])}
              </summary>
              <p className="m-0 pt-2 text-sm">
                {t(($) => $['probation.duration'])} · {hr.appliedPreset.settings.durationDays}
              </p>
              <ProbationPlanSnapshot plan={hr.appliedPreset.settings.plan} />
            </details>
          </div>
          {hr.setup.hrNotes && (
            <div>
              <strong>{t(($) => $['probation.privateNotes'])}</strong>
              <p className="m-0 whitespace-pre-wrap break-words">{hr.setup.hrNotes}</p>
            </div>
          )}
          {(!reviewHref || hr.canPrepareReview) && (
            <>
              <dl className="grid grid-cols-2 gap-3">
                <div>
                  <dt className="text-sm text-muted-foreground">
                    {t(($) => $['probation.prepareOn'])}
                  </dt>
                  <dd>{hr.prepareOn}</dd>
                </div>
                <div>
                  <dt className="text-sm text-muted-foreground">
                    {t(($) => $['probation.reviewDue'])}
                  </dt>
                  <dd>{hr.reviewDueOn}</dd>
                </div>
              </dl>
              {hr.canPrepareReview && (
                <Button disabled={prepare.isPending} onClick={() => prepare.mutate(undefined)}>
                  <ClipboardCheckIcon aria-hidden="true" />
                  {t(($) => $['probation.prepareReview'])}
                </Button>
              )}
              <ErrorMessage error={prepare.error} />
            </>
          )}
        </section>
      )}

      <div className="flex flex-wrap gap-2">
        {detail.canContribute && (
          <Button variant="outline" onClick={() => setPanel('contribute')}>
            <MessageSquarePlusIcon aria-hidden="true" />
            {t(($) => $['probation.contribute'])}
          </Button>
        )}
        {hr?.canExtend && (
          <Button variant="outline" onClick={() => setPanel('extension')}>
            <CalendarPlusIcon aria-hidden="true" />
            {t(($) => $['probation.extension'])}
          </Button>
        )}
        {hr?.canCancel && (
          <Button variant="outline" onClick={() => setPanel('cancel')}>
            <XIcon aria-hidden="true" />
            {t(($) => $['probation.cancel'])}
          </Button>
        )}
      </div>
      <ProbationCaseHistory history={detail.history} />

      {panel === 'setup' && hr && (
        <ProbationSetupPanel
          organizationSlug={organizationSlug}
          detail={detail}
          setup={hr.setup}
          available={!!canSubmitPanel}
          onClose={() => setPanel(null)}
        />
      )}
      {panel && panel !== 'setup' && (panel === 'contribute' ? item.isOwnCase : hr) && (
        <ProbationActionPanel
          key={panel}
          organizationSlug={organizationSlug}
          detail={detail}
          action={panel}
          available={!!canSubmitPanel}
          onClose={() => setPanel(null)}
        />
      )}
    </div>
  );
}
