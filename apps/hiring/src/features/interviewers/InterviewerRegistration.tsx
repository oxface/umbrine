import { UserPlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useInfiniteQuery } from '@tanstack/react-query';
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
import { interviewersApi, type InterviewerExpertise, type InterviewerPool } from './api';
import {
  useRegisterInterviewer,
  useRegisterOpeningInterviewers,
} from './useInterviewerRegistration';

type RegistrationTarget =
  | { opening?: undefined; onRegistered: (profile: InterviewerExpertise) => void }
  | {
      // The pool version the user's selection was made against.
      opening: { slug: string; poolVersion: InterviewerPool['version'] };
      onRegistered: (pool: InterviewerPool) => void;
    };

export function InterviewerRegistration({
  organizationSlug,
  onClose,
  ...target
}: { organizationSlug: string; onClose: () => void } & RegistrationTarget) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const opening = target.opening;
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
  const registerOne = useRegisterInterviewer(organizationSlug, (profile) => {
    if (!target.opening) target.onRegistered(profile);
  });
  const registerAndAdd = useRegisterOpeningInterviewers(
    organizationSlug,
    opening?.slug ?? '',
    (pool) => {
      if (target.opening) target.onRegistered(pool);
    },
  );
  const register = opening ? registerAndAdd : registerOne;
  const submit = () => {
    if (opening)
      registerAndAdd.mutate({
        expectedVersion: opening.poolVersion,
        personIds: selections.map((person) => person.id),
      });
    else if (selected) registerOne.mutate(selected.id);
  };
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
            {t(($) => $[opening ? 'pool.registerAndAdd' : 'registry.register'])}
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
              if (opening && person) {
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
          {opening && selections.length > 0 && (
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
            onClick={submit}
          >
            <UserPlusIcon aria-hidden="true" />
            {t(($) => $[opening ? 'pool.registerAndAdd' : 'registry.register'])}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}
