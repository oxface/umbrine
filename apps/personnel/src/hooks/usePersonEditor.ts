import { useEffect, useState } from 'react';
import { useBlocker } from '@tanstack/react-router';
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
  const personKey = ['person', account.user.id, organizationSlug, initial.slug];
  const invalidate = async () => {
    await client.invalidateQueries({ queryKey: ['people', account.user.id, organizationSlug] });
    await client.invalidateQueries({
      queryKey: ['person-history', account.user.id, organizationSlug, initial.slug],
    });
  };
  const save = useMutation({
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
  const { mutate: saveDraft, isPending: saving, error: saveError } = save;
  useEffect(() => {
    if (!dirty || !canManage || saving || saveError) return;
    const timeout = window.setTimeout(
      () => saveDraft({ profile: draft, expectedVersion: version }),
      700,
    );
    return () => window.clearTimeout(timeout);
  }, [draft, version, dirty, canManage, saving, saveError, saveDraft]);
  const apply = useMutation({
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
  if (initial.version !== version && !dirty && !saving && !saveError && !apply.isPending) {
    setDraft(initial.draft);
    setSaved(initial.draft);
    setRecorded(initial.recorded);
    setVersion(initial.version);
  }
  useBlocker({
    shouldBlockFn: () =>
      (dirty || saving) && !window.confirm('This draft has unsaved changes. Leave this page?'),
    enableBeforeUnload: dirty || saving,
  });
  const update = (profile: Profile) => {
    setDraft(profile);
    apply.reset();
  };
  return { draft, update, recorded, dirty, save, apply };
}
