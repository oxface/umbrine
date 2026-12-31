import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon, RefreshCwIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardHeader, CardContent, CardDescription } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { OpeningCoverage } from './OpeningCoverage';
import { PoolMembers } from './PoolMembers';
import { InterviewerRegistration } from './InterviewerRegistration';
import { InterviewerExpertiseSheet } from './InterviewerExpertiseSheet';
import { PagedPersonPicker, type PersonOption } from '@/shared/people/PagedPersonPicker';
import { useOpeningInterviewerPool } from './useOpeningInterviewerPool';
import type { PoolMember } from './api';
export function OpeningInterviewerPool({
  organizationSlug,
  openingSlug,
  canMaintain,
  compact = false,
}: {
  organizationSlug: string;
  openingSlug: string;
  canMaintain: boolean;
  compact?: boolean;
}) {
  const { t } = useTranslation('hiring');
  const { t: common } = useTranslation('common');
  const permissions = useHiringPermissions(organizationSlug);
  const pool = useOpeningInterviewerPool(organizationSlug, openingSlug, canMaintain);
  const [registering, setRegistering] = useState(false);
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const [expertiseMember, setExpertiseMember] = useState<PoolMember | null>(null);
  return (
    <QueryContent state={pool.query} loading={t(($) => $['pool.loading'])}>
      {(detail) => {
        const candidates = (pool.candidates.data?.pages.flatMap((page) => page.items) ?? []).filter(
          (member) => !detail.members.some((assigned) => assigned.personId === member.personId),
        );
        const options = candidates.map((member) => ({
          id: member.personId,
          label: member.displayName,
          description: [
            t(($) => $['registry.suggestion'], {
              covered: member.coveredCriteria,
              total: member.totalCriteria,
              added: member.additionalCriteria,
            }),
            Number(member.reviewRequiredCriteria) > 0
              ? t(($) => $['registry.reviewCount'], {
                  count: Number(member.reviewRequiredCriteria),
                })
              : '',
          ]
            .filter(Boolean)
            .join(' · '),
        }));
        const change = (personIds: string[]) =>
          pool.save.mutate(
            { expectedVersion: detail.version, personIds },
            {
              onSuccess: () => {
                setSelected(null);
                pool.setSearch('');
              },
            },
          );
        return (
          <div className="grid min-w-0 gap-6">
            <Card role="region" aria-label={t(($) => $['pool.title'])}>
              <CardHeader className="gap-3">
                <h2 className="m-0 text-base font-semibold">{t(($) => $['pool.title'])}</h2>
                <CardDescription>{t(($) => $['pool.description'])}</CardDescription>
                {!compact && (
                  <Link
                    to="/organizations/$organizationSlug/interviewers"
                    params={{ organizationSlug }}
                    className="text-sm underline underline-offset-4"
                  >
                    {t(($) => $['registry.open'])}
                  </Link>
                )}
              </CardHeader>
              <CardContent className="grid min-w-0 gap-6">
                {canMaintain && (
                  <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
                    <div className="min-w-0 flex-1">
                      <PagedPersonPicker
                        label={t(($) => $['pool.member'])}
                        items={options}
                        value={selected}
                        search={pool.search}
                        onSearch={pool.setSearch}
                        onSelect={setSelected}
                        pending={pool.candidates.isFetching}
                        disabled={pool.save.isPending || !!pool.candidates.error}
                        hasMore={pool.candidates.hasNextPage}
                        onMore={() => void pool.candidates.fetchNextPage()}
                      />
                    </div>
                    <Button
                      disabled={
                        !selected ||
                        pool.save.isPending ||
                        !candidates.some((x) => x.personId === selected.id)
                      }
                      onClick={() =>
                        selected &&
                        change([...detail.members.map((member) => member.personId), selected.id])
                      }
                    >
                      <PlusIcon aria-hidden="true" />
                      {t(($) => $['pool.add'])}
                    </Button>
                  </div>
                )}
                {canMaintain && permissions.canMaintainInterviewers && (
                  <Button
                    variant="outline"
                    className="justify-self-start"
                    onClick={() => setRegistering(true)}
                  >
                    {t(($) => $['pool.registerAndAdd'])}
                  </Button>
                )}
                <ErrorMessage error={pool.candidates.error ?? pool.save.error} />
                {pool.candidates.error && (
                  <Button variant="outline" onClick={() => void pool.candidates.refetch()}>
                    <RefreshCwIcon aria-hidden="true" />
                    {common(($) => $['feedback.retry'])}
                  </Button>
                )}
                {(pool.save.isPending || pool.save.isSuccess) && (
                  <div>
                    <SaveStatus
                      state={pool.save.isPending ? 'saving' : 'saved'}
                      label={common(
                        ($) => $[pool.save.isPending ? 'activity.saving' : 'activity.saved'],
                      )}
                    />
                  </div>
                )}
                <PoolMembers
                  members={detail.members}
                  canMaintain={canMaintain}
                  pending={pool.save.isPending}
                  onOpen={setExpertiseMember}
                  onRemove={(member) =>
                    change(
                      detail.members
                        .filter((row) => row.personId !== member.personId)
                        .map((row) => row.personId),
                    )
                  }
                />
              </CardContent>
            </Card>
            {!compact && <OpeningCoverage coverage={detail.coverage} members={detail.members} />}
            {registering && (
              <InterviewerRegistration
                organizationSlug={organizationSlug}
                opening={{ slug: openingSlug, poolVersion: detail.version }}
                onClose={() => setRegistering(false)}
                onRegistered={() => setRegistering(false)}
              />
            )}
            {expertiseMember && (
              <InterviewerExpertiseSheet
                organizationSlug={organizationSlug}
                member={expertiseMember}
                canMaintain={permissions.canMaintainInterviewers}
                onClose={() => setExpertiseMember(null)}
              />
            )}
          </div>
        );
      }}
    </QueryContent>
  );
}
