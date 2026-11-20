import { useState } from 'react';
import { useInfiniteQuery, useMutation } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon, ListPlusIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { UnsavedChangesDialog } from '@umbrine/ui/components/unsaved-changes-dialog';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import {
  Combobox,
  ComboboxInput,
  ComboboxContent,
  ComboboxList,
  ComboboxItem,
  ComboboxEmpty,
} from '@umbrine/ui/components/combobox';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { considerationsApi } from '../considerations/api';
import { candidatesApi } from './api';
import { RegisterCandidateForOpeningForm } from './RegisterCandidateForOpeningForm';
import type { components } from '@umbrine/api-client/schema';
type Candidate = components['schemas']['CandidateSummary'];

export function AddCandidateToOpening({
  organizationSlug,
  openingSlug,
}: {
  organizationSlug: string;
  openingSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const permissions = useHiringPermissions(organizationSlug);
  const [open, setOpen] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [confirmDiscard, setConfirmDiscard] = useState(false);
  return (
    <>
      <Button onClick={() => setOpen(true)}>
        <PlusIcon aria-hidden="true" />
        {t(($) => $['cases.addCandidate'])}
      </Button>
      <Sheet
        open={open}
        onOpenChange={(next) => {
          if (!next && dirty) setConfirmDiscard(true);
          else setOpen(next);
        }}
      >
        <SheetContent side="responsive" className="sm:data-[side=responsive]:w-[min(44rem,90vw)]">
          <SheetHeader>
            <SheetTitle>{t(($) => $['cases.addCandidate'])}</SheetTitle>
            <SheetDescription>{t(($) => $['cases.addCandidateHelp'])}</SheetDescription>
          </SheetHeader>
          <div className="min-h-0 overflow-y-auto px-4 pb-4">
            <RecordTabs
              label={t(($) => $['cases.addCandidate'])}
              keepMounted
              items={[
                {
                  value: 'existing',
                  label: t(($) => $['cases.existingCandidate']),
                  content: (
                    <ExistingCandidatePicker
                      organizationSlug={organizationSlug}
                      openingSlug={openingSlug}
                    />
                  ),
                },
                ...(permissions.canMaintainCandidates
                  ? [
                      {
                        value: 'new',
                        label: t(($) => $['candidate.new']),
                        content: (
                          <RegisterCandidateForOpeningForm
                            organizationSlug={organizationSlug}
                            openingSlug={openingSlug}
                            onDirtyChange={setDirty}
                          />
                        ),
                      },
                    ]
                  : []),
              ]}
            />
          </div>
        </SheetContent>
      </Sheet>
      <UnsavedChangesDialog
        open={confirmDiscard}
        onStay={() => setConfirmDiscard(false)}
        onLeave={() => {
          setConfirmDiscard(false);
          setDirty(false);
          setOpen(false);
        }}
      />
    </>
  );
}

function ExistingCandidatePicker({
  organizationSlug,
  openingSlug,
}: {
  organizationSlug: string;
  openingSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const navigate = useNavigate();
  const list = useServerCollection();
  const [selected, setSelected] = useState<Candidate | null>(null);
  const [includeBackgroundNotes, setIncludeBackgroundNotes] = useState(false);
  const query = useInfiniteQuery({
    queryKey: ['candidate-options', account.user.id, organizationSlug, list.query.search],
    initialPageParam: 0,
    queryFn: ({ pageParam }) =>
      candidatesApi.list(organizationSlug, { ...list.query, pageIndex: pageParam }),
    getNextPageParam: (last) =>
      (Number(last.pageIndex) + 1) * Number(last.pageSize) < Number(last.totalCount)
        ? Number(last.pageIndex) + 1
        : undefined,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      considerationsApi.create(organizationSlug, {
        candidateSlug: selected!.slug,
        openingSlug,
        includeBackgroundNotes,
      }),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/considerations/$considerationSlug',
        params: { organizationSlug, considerationSlug: result.slug },
        search: { from: 'opening' },
      }),
  });
  return (
    <div className="grid gap-4">
      <Combobox<Candidate>
        items={query.data?.pages.flatMap((p) => p.items) ?? []}
        filter={null}
        value={selected}
        inputValue={list.search}
        itemToStringLabel={(item) => item.name || item.email || t(($) => $['candidate.untitled'])}
        isItemEqualToValue={(a, b) => a.slug === b.slug}
        disabled={create.isPending}
        onInputValueChange={(value, details) => {
          if (details.reason === 'input-change') {
            list.setSearch(value);
            setSelected(null);
          }
        }}
        onValueChange={(value) => {
          setSelected(value);
          list.setSearch(value?.name ?? '');
        }}
      >
        <ComboboxInput aria-label={t(($) => $['cases.findCandidate'])} />
        <ComboboxContent>
          <ComboboxEmpty>{t(($) => $['candidate.empty'])}</ComboboxEmpty>
          <ComboboxList>
            {(item: Candidate) => (
              <ComboboxItem key={item.slug} value={item}>
                <span className="grid">
                  <span>{item.name || t(($) => $['candidate.untitled'])}</span>
                  <span className="text-xs text-muted-foreground">{item.email}</span>
                </span>
              </ComboboxItem>
            )}
          </ComboboxList>
          {query.hasNextPage && (
            <Button
              variant="outline"
              disabled={query.isFetchingNextPage}
              onClick={() => void query.fetchNextPage()}
            >
              <ListPlusIcon aria-hidden="true" />
              {t(($) => $['cases.moreCandidates'])}
            </Button>
          )}
        </ComboboxContent>
      </Combobox>
      <label className="flex items-center gap-2 text-sm">
        <Checkbox
          checked={includeBackgroundNotes}
          onCheckedChange={(value) => setIncludeBackgroundNotes(value === true)}
        />
        {t(($) => $['cases.includeBackgroundNotes'])}
      </label>
      <Button
        className="justify-self-start"
        disabled={!selected || create.isPending}
        onClick={() => create.mutate()}
      >
        <PlusIcon aria-hidden="true" />
        {t(($) => $['cases.addToThisOpening'])}
      </Button>
      <ErrorMessage error={query.error ?? create.error} />
    </div>
  );
}
