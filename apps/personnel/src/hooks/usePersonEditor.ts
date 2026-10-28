import { useEffect, useState } from 'react';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, type Person, type Profile } from '../api';
import { useAccount } from '@umbrine/auth';
const same = (a: Profile, b: Profile) =>
  a.displayName === b.displayName && a.contactEmail === b.contactEmail;
export function usePersonEditor(organizationSlug: string, initial: Person, canManage: boolean) {
  const account = useAccount();
  const client = useQueryClient();
  const [draft, setDraft] = useState(initial.draft);
  const [saved, setSaved] = useState(initial.draft);
  const [version, setVersion] = useState(initial.version);
  const [recorded, setRecorded] = useState(initial.recorded);
  const dirty = !same(draft, saved);
  const isApplied = recorded !== null && same(draft, recorded);
  const personKey = ['person', account.user.id, organizationSlug, initial.slug];
  const invalidate = async () => {
    await client.invalidateQueries({ queryKey: ['people', account.user.id, organizationSlug] });
    await client.invalidateQueries({
      queryKey: ['person-history', account.user.id, organizationSlug, initial.slug],
    });
  };
  const invalidateCandidates = () =>
    Promise.all([
      client.invalidateQueries({
        queryKey: ['account-candidates', account.user.id, organizationSlug],
      }),
      client.invalidateQueries({ queryKey: ['hr-candidates', account.user.id, organizationSlug] }),
    ]);
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: { profile: Profile; expectedVersion: Person['version'] }) =>
      api.save(
        organizationSlug,
        initial.slug,
        request.profile,
        request.expectedVersion,
        account.csrfToken,
      ),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: personKey });
      client.setQueryData(personKey, result);
      setSaved(result.draft);
      setVersion(result.version);
      await invalidate();
    },
  });
  const accountChange = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (
      change: ({ userId: string } | { reason: string }) & { expectedVersion: Person['version'] },
    ) =>
      'userId' in change
        ? api.linkAccount(
            organizationSlug,
            initial.slug,
            change.userId,
            change.expectedVersion,
            account.csrfToken,
          )
        : api.unlinkAccount(
            organizationSlug,
            initial.slug,
            change.reason,
            change.expectedVersion,
            account.csrfToken,
          ),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: personKey });
      client.setQueryData(personKey, result);
      setVersion(result.version);
      await invalidate();
      await invalidateCandidates();
    },
  });
  const hrChange = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (change: {
      userId: string;
      isAssigned: boolean;
      expectedVersion: Person['version'];
    }) => api.changeResponsibleHr(organizationSlug, initial.slug, change, account.csrfToken),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: personKey });
      client.setQueryData(personKey, result);
      setVersion(result.version);
      await invalidate();
      await invalidateCandidates();
    },
  });
  const { mutate: saveDraft, isPending: saving, error: saveError } = save;
  useEffect(() => {
    if (
      !dirty ||
      !canManage ||
      saving ||
      saveError ||
      accountChange.isPending ||
      hrChange.isPending
    )
      return;
    const timeout = window.setTimeout(
      () => saveDraft({ profile: draft, expectedVersion: version }),
      700,
    );
    return () => window.clearTimeout(timeout);
  }, [
    draft,
    version,
    dirty,
    canManage,
    saving,
    saveError,
    saveDraft,
    accountChange.isPending,
    hrChange.isPending,
  ]);
  const apply = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.apply(organizationSlug, initial.slug, version, account.csrfToken),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: personKey });
      client.setQueryData(personKey, result);
      setDraft(result.draft);
      setSaved(result.draft);
      setVersion(result.version);
      setRecorded(result.recorded);
      await invalidate();
    },
  });
  // Adopt a refreshed server snapshot only while the editor has no local work to preserve.
  if (
    initial.version !== version &&
    !dirty &&
    !saving &&
    !saveError &&
    !apply.isPending &&
    !accountChange.isPending &&
    !hrChange.isPending
  ) {
    setDraft(initial.draft);
    setSaved(initial.draft);
    setRecorded(initial.recorded);
    setVersion(initial.version);
  }
  const pending = saving || apply.isPending || accountChange.isPending || hrChange.isPending;
  useUnsavedChanges(dirty || pending);
  const update = (profile: Profile) => {
    setDraft(profile);
    apply.reset();
  };
  return {
    draft,
    update,
    recorded,
    dirty,
    isApplied,
    save,
    apply,
    accountChange,
    hrChange,
    version,
  };
}
