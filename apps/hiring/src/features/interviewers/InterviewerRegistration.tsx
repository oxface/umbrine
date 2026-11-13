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
}: {
  organizationSlug: string;
  onClose: () => void;
  onRegistered: (profile: InterviewerExpertise) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const [search, setSearch] = useState('');
  const [selected, setSelected] = useState<PersonOption | null>(null);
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
    mutationFn: (personId: string) => interviewersApi.register(organizationSlug, personId),
    onSuccess: async (profile) => {
      await client.invalidateQueries({
        queryKey: ['interviewer-registry', account.user.id, organizationSlug],
      });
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
          <SheetTitle>{t(($) => $['registry.register'])}</SheetTitle>
          <SheetDescription>{t(($) => $['registry.registrationHelp'])}</SheetDescription>
        </SheetHeader>
        <div className="grid gap-5 overflow-y-auto p-5">
          <PagedPersonPicker
            label={t(($) => $['registry.person'])}
            items={(candidates.data?.pages.flatMap((page) => page.items) ?? []).map((person) => ({
              id: person.personId,
              label: person.displayName,
              description: person.personSlug,
            }))}
            value={selected}
            search={search}
            onSearch={setSearch}
            onSelect={setSelected}
            pending={candidates.isFetching}
            disabled={register.isPending || !!candidates.error}
            hasMore={candidates.hasNextPage}
            onMore={() => void candidates.fetchNextPage()}
          />
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['registry.recordedOnly'])}
          </p>
          <ErrorMessage error={candidates.error ?? register.error} />
          <Button
            disabled={!selected || register.isPending}
            onClick={() => selected && register.mutate(selected.id)}
          >
            <UserPlusIcon aria-hidden="true" />
            {t(($) => $['registry.register'])}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
