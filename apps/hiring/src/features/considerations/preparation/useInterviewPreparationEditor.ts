import { useForm, useSelector } from '@tanstack/react-form';
import { replaceEqualDeep, useMutation, useQueryClient } from '@tanstack/react-query';
import { useLayoutEffect, useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { preparationApi, type InterviewPreparation, type PreparedSection } from './api';

export function useInterviewPreparationEditor(
  organizationSlug: string,
  initial: InterviewPreparation,
  editable: boolean,
  assistantPending = false,
) {
  const activityKey = Number(initial.activityKey ?? 0);
  const account = useAccount();
  const client = useQueryClient();
  const [record, setRecord] = useState(initial);
  const [reviewedSources, setReviewedSources] = useState(!initial.isSourceChanged);
  const [saved, setSaved] = useState(initial.sections);
  const [replacement, setReplacement] = useState(initial.sections);
  const form = useForm({ defaultValues: { sections: initial.sections } });
  const sections = useSelector(form.store, (state) => state.values.sections);
  const dirty = replaceEqualDeep(saved, sections) !== saved;
  const key = [
    'interview-preparation',
    account.user.id,
    organizationSlug,
    initial.considerationSlug,
    activityKey,
  ];
  const replace = (result: InterviewPreparation) => {
    setRecord(result);
    setSaved(result.sections);
    form.reset({ sections: result.sections });
    setReviewedSources(!result.isSourceChanged);
    client.setQueryData(key, result);
  };
  const refresh = useRefreshPhase();
  const save = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: () =>
      preparationApi.save(
        organizationSlug,
        initial.considerationSlug,
        {
          sections: sections.map((x) => x.selection),
          expectedVersion: record.version,
          expectedSourceVersion: record.sourceVersion,
        },
        activityKey,
      ),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      replace(result);
      refresh.enter(run);

      await client.invalidateQueries({
        queryKey: [
          'consideration-history',
          account.user.id,
          organizationSlug,
          initial.considerationSlug,
        ],
      });
    },
  });
  const discard = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => preparationApi.get(organizationSlug, initial.considerationSlug, activityKey),
    onSuccess: (result) => {
      replace(result);
      save.reset();
    },
  });
  const pending = save.isPending || discard.isPending || assistantPending;
  useLayoutEffect(() => {
    form.reset({ sections: replacement });
  }, [form, replacement]);
  if (
    initial !== record &&
    BigInt(initial.version) >= BigInt(record.version) &&
    !dirty &&
    !pending &&
    !save.error
  ) {
    setRecord(initial);
    setSaved(initial.sections);
    setReplacement(initial.sections);
    setReviewedSources(!initial.isSourceChanged);
  }
  useUnsavedChanges(
    dirty || (save.isPending && !refresh.isActive(save)) || discard.isPending || assistantPending,
  );
  const update = (index: number, next: PreparedSection) =>
    form.setFieldValue('sections', (previous) => previous.map((x, i) => (i === index ? next : x)));
  return {
    replaceFromSavedRecord: async (result: InterviewPreparation) => {
      replace(result);
      save.reset();
      await client.invalidateQueries({
        queryKey: [
          'consideration-history',
          account.user.id,
          organizationSlug,
          initial.considerationSlug,
        ],
      });
    },
    record,
    sections,
    dirty,
    pending,
    save,
    discard,
    update,
    reviewedSources,
    editable: editable && !pending && reviewedSources,
    reviewSources: () => {
      form.setFieldValue(
        'sections',
        record.blueprint.content.sections.map((section) => ({
          section,
          selection: sections.find((x) => x.section.key === section.key)?.selection ?? {
            sectionKey: section.key,
            participantIds: [],
            materials: [],
            deliveryNotes: '',
          },
        })),
      );
      setReviewedSources(true);
    },
  };
}
export type InterviewPreparationEditor = ReturnType<typeof useInterviewPreparationEditor>;
