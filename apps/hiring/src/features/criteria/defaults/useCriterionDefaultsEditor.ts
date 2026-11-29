import { useState } from 'react';
import { replaceEqualDeep, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { api, type ScaleDefaults } from '../api';

export function useCriterionDefaultsEditor(organizationSlug: string, initial: ScaleDefaults) {
  const account = useAccount();
  const client = useQueryClient();
  const [saved, setSaved] = useState(initial);
  const [levels, setLevels] = useState(initial.levels);
  const { confirm } = useUnsavedChangesController();
  const dirty = replaceEqualDeep(saved.levels, levels) !== saved.levels;
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (snapshot: ScaleDefaults['levels']) =>
      api.saveScaleDefaults(organizationSlug, { expectedVersion: saved.version, levels: snapshot }),
    onSuccess: (result: ScaleDefaults, snapshot) => {
      client.setQueryData(['criterion-defaults', account.user.id, organizationSlug], result);
      setSaved(result);
      setLevels((current) =>
        replaceEqualDeep(snapshot, current) === snapshot ? result.levels : current,
      );
    },
  });
  const reload = useMutation({
    mutationFn: () => api.getScaleDefaults(organizationSlug),
    onSuccess: (result: ScaleDefaults) => {
      client.setQueryData(['criterion-defaults', account.user.id, organizationSlug], result);
      setSaved(result);
      setLevels(result.levels);
      save.reset();
    },
    meta: { errorDisplay: 'inline' },
  });
  const pending = save.isPending || reload.isPending;
  if (
    initial !== saved &&
    BigInt(initial.version) >= BigInt(saved.version) &&
    !dirty &&
    !pending &&
    !save.error &&
    !reload.error
  ) {
    setSaved(initial);
    setLevels(initial.levels);
  }
  useUnsavedChanges(dirty || pending);
  const move = (index: number, direction: number) =>
    setLevels((previous) => {
      const result = [...previous];
      [result[index], result[index + direction]] = [result[index + direction], result[index]];
      return result;
    });
  return {
    levels,
    setLevels,
    dirty,
    save,
    move,
    pending,
    error: save.error ?? reload.error,
    reloadSaved: async () => {
      if (await confirm()) reload.mutate();
    },
  };
}
