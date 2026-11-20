import { UserPlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PagedPersonPicker, type PersonOption } from '@/shared/people/PagedPersonPicker';
import { interviewersApi, type InterviewerExpertise } from './api';
export function InterviewerRegistration({
  organizationSlug,
  onClose,
  onRegistered,
  openingSlug,
}: {
  organizationSlug: string;
  onClose: () => void;
  openingSlug?: string;
  onRegistered: (profile: InterviewerExpertise) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const [selections, setSelections] = useState<PersonOption[]>([]);
  const debounced = useDebouncedValue(search, 300);
  const candidates = useInfiniteQuery({
    queryKey: ['interviewer-registration-candidates', account.user.id, organizationSlug, debounced],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      interviewersApi.registrationCandidates(organizationSlug, {
        pageIndex: pageParam,
        pageSize: 25,
        search: debounced,
      }),
    getNextPageParam: (page) =>
      (Number(page.pageIndex) + 1) * Number(page.pageSize) < Number(page.totalCount)
        ? Number(page.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const register = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: async (personIds: string[]) => {
      const profiles = [];
      for (const personId of personIds)
        profiles.push(await interviewersApi.register(organizationSlug, personId));

      if (openingSlug) {
        const pool = await interviewersApi.getPool(organizationSlug, openingSlug);
        const ids = [...new Set([...pool.members.map((member) => member.personId), ...personIds])];
        if (ids.length !== pool.members.length)
          await interviewersApi.savePool(organizationSlug, openingSlug, {
            expectedVersion: pool.version,
            personIds: ids,
          });
      }
      return profiles[0];
    },
    onSuccess: async (profile) => {
      await client.invalidateQueries({
        queryKey: ['interviewer-registry', account.user.id, organizationSlug],
      });
      if (openingSlug)
        await Promise.all([
          client.invalidateQueries({
            queryKey: ['opening-interviewer-pool', account.user.id, organizationSlug, openingSlug],
          }),
          client.invalidateQueries({
            queryKey: ['interviewer-candidates', account.user.id, organizationSlug, openingSlug],
          }),
          client.invalidateQueries({
            queryKey: ['interview-preparation', account.user.id, organizationSlug],
          }),
        ]);
      onRegistered(profile);
    },
  });
  return (
    <Sheet
      open
      onOpenChange={(open) => {
        if (!open && !register.isPending) onClose();
      }}
    >
      <SheetContent side="responsive">
        <SheetHeader>
          <SheetTitle>
            {t(($) => $[openingSlug ? 'pool.registerAndAdd' : 'registry.register'])}
          </SheetTitle>
          <SheetDescription>{t(($) => $['registry.registrationHelp'])}</SheetDescription>
        </SheetHeader>
        <div className="grid gap-5 overflow-y-auto p-5">
          <PagedPersonPicker
            label={t(($) => $['registry.person'])}
            items={(candidates.data?.pages.flatMap((page) => page.items) ?? [])
              .filter((person) => !selections.some((selection) => selection.id === person.personId))
              .map((person) => ({
                id: person.personId,
                label: person.displayName,
                description: person.personSlug,
              }))}
            value={selected}
            search={search}
            onSearch={setSearch}
            onSelect={(person) => {
              if (openingSlug && person) {
                setSelections((current) => [...current, person]);
                setSearch('');
              } else setSelected(person);
            }}
            pending={candidates.isFetching}
            disabled={register.isPending || !!candidates.error}
            hasMore={candidates.hasNextPage}
            onMore={() => void candidates.fetchNextPage()}
          />
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['registry.recordedOnly'])}
          </p>
          {openingSlug && selections.length > 0 && (
            <ul className="m-0 grid list-none gap-2 p-0">
              {selections.map((person) => (
                <li key={person.id} className="flex items-center justify-between gap-2 text-sm">
                  {person.label}
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    disabled={register.isPending}
                    onClick={() =>
                      setSelections((current) => current.filter((item) => item.id !== person.id))
                    }
                  >
                    {t(($) => $['pool.remove'], { name: person.label })}
                  </Button>
                </li>
              ))}
            </ul>
          )}
          <ErrorMessage error={candidates.error ?? register.error} />
          <Button
            disabled={(!selected && !selections.length) || register.isPending}
            onClick={() =>
              register.mutate(openingSlug ? selections.map((person) => person.id) : [selected!.id])
            }
          >
            <UserPlusIcon aria-hidden="true" />
            {t(($) => $[openingSlug ? 'pool.registerAndAdd' : 'registry.register'])}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
