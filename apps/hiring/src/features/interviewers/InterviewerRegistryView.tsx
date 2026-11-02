import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import { useInterviewerRegistry } from './useInterviewerRegistry';
import { InterviewerRegistration } from './InterviewerRegistration';
import { InterviewerExpertiseSheet } from './InterviewerExpertiseSheet';
import type { InterviewerExpertise } from './api';
export function InterviewerRegistryView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const { list, query, table } = useInterviewerRegistry(organizationSlug);
  const [registering, setRegistering] = useState(false);
  const [selected, setSelected] = useState<InterviewerExpertise | null>(null);
  return (
    <div className="grid min-w-0 gap-6">
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div className="grid gap-3">
          <h1 className="m-0">{t(($) => $['registry.title'])}</h1>
          <p className="m-0 text-sm">{t(($) => $['registry.description'])}</p>
        </div>
        {permissions.canMaintainInterviewers && (
          <Button onClick={() => setRegistering(true)}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['registry.register'])}
          </Button>
        )}
      </header>
      <ErrorMessage error={permissions.error} />
      <div className="flex flex-col gap-4 sm:flex-row sm:items-end">
        <TextField
          className="min-w-0 flex-1"
          label={t(($) => $['pool.search'])}
          value={list.search}
          onChange={list.setSearch}
        />
        <FieldSelect
          label={t(($) => $['pool.status'])}
          value={list.state}
          onChange={list.setState}
          options={['', 'accepting', 'paused', 'unavailable'].map((value) => ({
            value,
            label: t(
              ($) =>
                $[
                  value === 'accepting'
                    ? 'registry.accepting'
                    : value === 'paused'
                      ? 'registry.paused'
                      : value === 'unavailable'
                        ? 'registry.unavailable'
                        : 'anyState'
                ],
            ),
          }))}
        />
      </div>
      <QueryContent state={query} loading={t(($) => $['pool.loading'])}>
        {(result) => (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {result.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $['registry.title'])}
                identityColumn="name"
                recordLabel={(row) => row.displayName}
                onOpenRecord={setSelected}
              />
            ) : (
              <p className="p-5 text-sm">{t(($) => $['registry.empty'])}</p>
            )}
            <CollectionPagination
              total={Number(result.totalCount)}
              {...list.page}
              onPageChange={list.setPageIndex}
              onPageSizeChange={list.setPageSize}
            />
          </div>
        )}
      </QueryContent>
      {registering && (
        <InterviewerRegistration
          organizationSlug={organizationSlug}
          onClose={() => setRegistering(false)}
          onRegistered={(profile) => {
            setRegistering(false);
            setSelected(profile);
          }}
        />
      )}
      {selected && (
        <InterviewerExpertiseSheet
          organizationSlug={organizationSlug}
          member={{
            personId: selected.personId,
            personSlug: selected.personSlug,
            displayName: selected.displayName,
            isActive: selected.isAvailable && selected.isAcceptingInterviews,
            expertise: selected,
          }}
          canMaintain={permissions.canMaintainInterviewers}
          onClose={() => setSelected(null)}
        />
      )}
    </div>
  );
}
