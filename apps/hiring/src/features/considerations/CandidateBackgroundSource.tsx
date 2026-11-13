import { RefreshCwIcon } from 'lucide-react';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Badge } from '@umbrine/ui/components/badge';
import { Markdown } from '@umbrine/ui/components/markdown';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { candidatesApi } from '../candidates/api';
import { considerationsApi, type ConsiderationDetail } from './api';

export function CandidateBackgroundSource({
  organizationSlug,
  record,
  disabled,
  onChanged,
}: {
  organizationSlug: string;
  record: ConsiderationDetail;
  disabled: boolean;
  onChanged: (result: ConsiderationDetail) => Promise<void>;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const client = useQueryClient();
  const [desiredSelection, setDesiredSelection] = useState<boolean | null>(null);
  const profile = useQuery({
    queryKey: ['candidate', account.user.id, organizationSlug, record.candidate.slug],
    queryFn: () => candidatesApi.get(organizationSlug, record.candidate.slug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  const selection = useMutation({
    mutationFn: (include: boolean) =>
      considerationsApi.selectBackground(organizationSlug, record.slug, {
        include,
        expectedVersion: record.version,
        expectedCandidateVersion: profile.data!.version,
      }),
    meta: { errorDisplay: 'inline', activity: 'work' },
    onSettled: () => setDesiredSelection(null),
    onSuccess: async (result) => {
      await onChanged(result);
      await client.invalidateQueries({
        queryKey: ['candidate-brief', account.user.id, organizationSlug, record.slug],
      });
    },
  });
  return (
    <section
      aria-label={t(($) => $['candidate.backgroundNotes'])}
      className="grid gap-3 rounded-lg border border-border p-4"
    >
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['candidate.backgroundNotes'])}</h3>
      <p className="m-0 text-xs text-muted-foreground">{t(($) => $['cases.backgroundHelp'])}</p>
      <QueryContent state={profile} loading={t(($) => $['candidate.loading'])}>
        {(candidate) => (
          <>
            <label className="flex min-h-10 items-center gap-2 text-sm">
              <Checkbox
                checked={desiredSelection ?? record.usesCandidateBackgroundNotes}
                disabled={disabled || selection.isPending}
                onCheckedChange={(checked) => {
                  setDesiredSelection(checked === true);
                  selection.mutate(checked === true);
                }}
              />
              {t(($) => $['cases.backgroundUse'])}
            </label>
            <Badge variant="secondary" className="justify-self-start">
              {t(
                ($) =>
                  $[
                    record.usesCandidateBackgroundNotes
                      ? 'cases.backgroundSelected'
                      : 'cases.backgroundNotSelected'
                  ],
              )}
            </Badge>
            <div className="max-h-72 overflow-y-auto">
              <Markdown>
                {(record.usesCandidateBackgroundNotes
                  ? record.context.backgroundNotes
                  : candidate.sources.backgroundNotes) || t(($) => $['cases.backgroundEmpty'])}
              </Markdown>
            </div>
            {record.usesCandidateBackgroundNotes &&
              record.context.backgroundNotes !== candidate.sources.backgroundNotes && (
                <div className="grid gap-3 rounded-md bg-muted p-3" role="status">
                  <p className="m-0 text-sm">{t(($) => $['cases.backgroundChanged'])}</p>
                  <Button
                    variant="outline"
                    className="justify-self-start"
                    disabled={disabled || selection.isPending}
                    onClick={() => selection.mutate(true)}
                  >
                    <RefreshCwIcon aria-hidden="true" />
                    {t(($) => $['cases.backgroundRefresh'])}
                  </Button>
                </div>
              )}
          </>
        )}
      </QueryContent>
      <ErrorMessage error={selection.error} />
    </section>
  );
}
