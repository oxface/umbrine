import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { useLayoutEffect, useMemo, useState } from 'react';
import { assessmentFormatApi, type InterviewReportFormatDefaults } from './api';

export function useFormatDefaultsQuery(organizationSlug: string) {
  const { user } = useAccount();
  const queryKey = ['interview-report-format-defaults', user.id, organizationSlug] as const;
  const defaultsQuery = useQuery({
    queryKey,
    queryFn: () => assessmentFormatApi.getDefaults(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return { queryKey, defaultsQuery, editorKey: `${user.id}:${organizationSlug}` };
}

export type FormatDefaultsEditorOptions = {
  initial: InterviewReportFormatDefaults;
  organizationSlug: string;
  queryKey: ReturnType<typeof useFormatDefaultsQuery>['queryKey'];
  fetchDefaults: () => Promise<InterviewReportFormatDefaults | undefined>;
};

function formatValues(record: InterviewReportFormatDefaults) {
  return {
    overallSummary: record.overallSummary ?? '',
    criterionFinding: record.criterionFinding ?? '',
  };
}

export function useFormatDefaultsEditor({
  initial,
  organizationSlug,
  queryKey,
  fetchDefaults,
}: FormatDefaultsEditorOptions) {
  const client = useQueryClient();
  const { confirm } = useUnsavedChangesController();
  const [saved, setSaved] = useState(initial);
  const [reloading, setReloading] = useState(false);
  const persisted = useMemo(() => formatValues(saved), [saved]);
  const form = useForm({ defaultValues: persisted });
  useLayoutEffect(() => {
    form.reset(persisted);
  }, [form, persisted]);

  const values = useSelector(form.store, (state) => state.values);
  const dirty =
    values.overallSummary !== persisted.overallSummary ||
    values.criterionFinding !== persisted.criterionFinding;
  const refresh = useRefreshPhase();
  const save = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (snapshot: ReturnType<typeof formatValues>) =>
      assessmentFormatApi.saveDefaults(organizationSlug, {
        ...snapshot,
        expectedVersion: saved.version,
      }),
    onMutate: refresh.newRun,
    onSuccess: async (result, _values, run) => {
      setSaved(result);
      refresh.enter(run);

      // A write response is not a read admission. Do not cancel an in-flight refusal.
      await client.invalidateQueries({ queryKey, exact: true }, { cancelRefetch: false });
    },
  });
  const pending = save.isPending || reloading;
  useUnsavedChanges(dirty || (save.isPending && !refresh.isActive(save)) || reloading);
  if (!dirty && !pending && BigInt(initial.version) > BigInt(saved.version)) {
    setSaved(initial);
  }

  const reload = async () => {
    if (!(await confirm())) return;
    setReloading(true);
    try {
      const result = await fetchDefaults();
      if (result) {
        if (result === saved) form.reset(persisted);
        else setSaved(result);
        save.reset();
      }
    } finally {
      setReloading(false);
    }
  };

  return {
    form,
    pending,
    dirty,
    save,
    reload,
    submit: () => {
      if (dirty && !pending) save.mutate(values);
    },
  };
}
