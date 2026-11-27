import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { baselineApi } from './baseline-api';
import type { Assessment } from './api';

type SourceSkill = Assessment['content']['skills'][number];

export function HistoricalBaselineRequests({
  organizationSlug,
  assessment,
  disabled,
}: {
  organizationSlug: string;
  assessment: Assessment;
  disabled: boolean;
}) {
  const { t } = useTranslation('assessmentHistory');
  const { user } = useAccount();
  const cache = useQueryClient();
  const key = ['historical-baseline-requests', user.id, organizationSlug, assessment.slug];
  const query = useQuery({
    queryKey: key,
    queryFn: () => baselineApi.own(organizationSlug, assessment.slug),
    meta: { errorDisplay: 'inline' },
  });
  const submit = useMutation({
    mutationFn: (skillKey: string) =>
      baselineApi.request(organizationSlug, assessment.slug, {
        skillKey,
        expectedSourceVersion: assessment.version,
      }),
    onSuccess: (result) => {
      cache.setQueryData(key, (previous: typeof query.data) => [
        ...(previous ?? []).filter((item) => item.sourceSkillKey !== result.sourceSkillKey),
        result,
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });
  const ready = assessment.state === 'recorded' && assessment.content.asOf !== null;
  const requests = new Map(query.data?.map((request) => [request.sourceSkillKey, request]));
  const rated = assessment.content.skills.filter((skill) => skill.assessedLevel?.trim());
  const columns: ColumnDef<typeof collectionTableFeatures, SourceSkill>[] = [
    { id: 'name', header: t(($) => $.skillName), accessorKey: 'skillName' },
    { id: 'rating', header: t(($) => $.baselineSourceRating), accessorKey: 'assessedLevel' },
    {
      id: 'status',
      header: t(($) => $.baselineStatus),
      cell: ({ row }) => {
        const request = requests.get(row.original.key);
        return request ? (
          <div className="flex flex-wrap items-center gap-2">
            <Badge variant="secondary">{t(($) => $[request.status])}</Badge>
            {request.mapping && (
              <span>
                {request.mapping.skillName} · {request.mapping.levelLabel}
              </span>
            )}
          </div>
        ) : (
          '—'
        );
      },
    },
    {
      id: 'action',
      header: t(($) => $.baselineAction),
      cell: ({ row }) => {
        const request = requests.get(row.original.key);
        return ready && (!request || request.status === 'SourceChanged') ? (
          <Button
            size="sm"
            variant="outline"
            aria-label={t(($) => $.shareSkillForConfirmation, { skill: row.original.skillName })}
            disabled={disabled || submit.isPending}
            onClick={() => submit.mutate(row.original.key)}
          >
            {t(($) => $.shareForConfirmation)}
          </Button>
        ) : null;
      },
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: rated,
    getRowId: (row) => row.key,
    manualSorting: true,
    enableSorting: false,
  });

  return (
    <div className="grid gap-4">
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.baselineShareHelp)}</p>
      {!ready && <p className="m-0 text-sm">{t(($) => $.baselineRequiresDatedSource)}</p>}
      <ErrorMessage error={submit.error} />
      {submit.isSuccess && (
        <div>
          <SaveStatus state="saved" label={t(($) => $.baselineShared)} />
        </div>
      )}
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {() =>
          rated.length ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $.baselineTab)}
                identityColumn="name"
                recordLabel={(row) => row.skillName}
                columnWidths={{ name: '22%', rating: '16%', status: '35%', action: '27%' }}
              />
            </div>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $.noRatedHistoricalSkills)}
            </p>
          )
        }
      </QueryContent>
    </div>
  );
}
