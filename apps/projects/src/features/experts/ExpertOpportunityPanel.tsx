import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import { expertsApi, type ExpertOpportunityReview } from './api';
import { ExpertSchedulePanel } from './ExpertSchedulePanel';
import { useExpertRequestMutation } from './useExpertRequests';

type Response = ExpertOpportunityReview['responses'][number];

export function ExpertOpportunityPanel({
  organizationSlug,
  requestId,
  opportunity,
  startsOn,
  endsOn,
}: {
  organizationSlug: string;
  requestId: string;
  opportunity: ExpertOpportunityReview;
  startsOn: string;
  endsOn: string;
}) {
  const { t } = useTranslation('projects');
  const select = useExpertRequestMutation(organizationSlug, (id: string) =>
    expertsApi.selectInterest(organizationSlug, requestId, id),
  );
  const close = useExpertRequestMutation(organizationSlug, () =>
    expertsApi.closeOpportunity(organizationSlug, requestId),
  );
  const busy = close.isPending || select.isPending;
  const columns: ProjectColumn<Response>[] = [
    { id: 'name', header: t(($) => $.person), accessorKey: 'displayName' },
    {
      id: 'note',
      header: t(($) => $.expertInterestNote),
      cell: ({ row }) => (
        <p className="m-0 max-w-lg wrap-break-word whitespace-pre-wrap">{row.original.note}</p>
      ),
    },
    {
      id: 'status',
      header: t(($) => $.expertResponseStatus),
      cell: ({ row }) => t(($) => $.expertInterestStatus[row.original.status]),
    },
    {
      id: 'select',
      header: t(($) => $.expertParticipant),
      enableSorting: false,
      cell: ({ row }) =>
        !opportunity.isClosed &&
        row.original.status === 'Interested' && (
          <Button
            variant="outline"
            size="sm"
            disabled={busy}
            onClick={() => select.mutate(row.original.id)}
          >
            {t(($) => $.expertSelectParticipant)}
          </Button>
        ),
    },
  ];
  return (
    <section className="grid gap-4">
      <header className="flex flex-wrap items-start justify-between gap-3">
        <div className="grid gap-1">
          <h2 className="m-0 text-lg font-semibold">{t(($) => $.expertOpportunityResponses)}</h2>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $.expertOpportunityAudienceSummary, {
              audience:
                opportunity.audience === 'Organization'
                  ? t(($) => $.expertOrganizationAudience)
                  : t(($) => $.expertSelectedAudience, { count: Number(opportunity.audienceSize) }),
              deadline: opportunity.interestDeadline,
            })}
          </p>
        </div>
        {!opportunity.isClosed && (
          <Button variant="outline" disabled={busy} onClick={() => close.mutate()}>
            {t(($) => $.expertCloseOpportunity)}
          </Button>
        )}
      </header>
      <ErrorMessage error={select.error || close.error} />
      {!opportunity.isClosed && (
        <ExpertSchedulePanel
          organizationSlug={organizationSlug}
          people={opportunity.responses.filter((response) => response.status === 'Interested')}
          startsOn={startsOn}
          endsOn={endsOn}
        />
      )}
      <ProjectCollection
        columns={columns}
        rows={opportunity.responses}
        label={t(($) => $.expertOpportunityResponses)}
        searchLabel={t(($) => $.filterExpertsByName)}
        empty={t(($) => $.expertNoResponses)}
        recordLabel={(response) => response.displayName}
      />
    </section>
  );
}
