import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { api, type ScaleDefaults } from '../api';

export function useCriterionDefaultsEditor(organizationSlug: string, initial: ScaleDefaults) {
  const account = useAccount();
  const client = useQueryClient();
  const [levels, setLevels] = useState(initial.levels);
  const dirty = JSON.stringify(levels) !== JSON.stringify(initial.levels);
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      api.saveDefaults(
        organizationSlug,
        { expectedVersion: initial.version, levels },
        account.csrfToken,
      ),
    onSuccess: (result: ScaleDefaults) =>
      client.setQueryData(['criterion-defaults', account.user.id, organizationSlug], result),
  });
  useUnsavedChanges(dirty || save.isPending);
  const move = (index: number, direction: number) =>
    setLevels((previous) => {
      const result = [...previous];
      [result[index], result[index + direction]] = [result[index + direction], result[index]];
      return result;
    });
  return { levels, setLevels, dirty, save, move };
}
