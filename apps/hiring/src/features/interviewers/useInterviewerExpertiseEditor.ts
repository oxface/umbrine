import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { replaceEqualDeep, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  useUnsavedChanges,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { interviewersApi, type InterviewerExpertise, type Qualification } from './api';
const fields = (profile: InterviewerExpertise) => ({
  qualifications: profile.criteria.map((x) => x.qualification),
  isAcceptingInterviews: profile.isAcceptingInterviews,
  technologies: profile.technologies.join('\n'),
  notes: profile.notes,
});
export function useInterviewerExpertiseEditor(
  organizationSlug: string,
  initial: InterviewerExpertise,
  onSaved: () => void,
) {
  const account = useAccount();
  const client = useQueryClient();
  const guard = useUnsavedChangesController();
  const [saved, setSaved] = useState(initial);
  const form = useForm({ defaultValues: fields(initial) });
  const values = useSelector(form.store, (state) => state.values);
  const savedValues = fields(saved);
  const dirty = replaceEqualDeep(savedValues, values) !== savedValues;
  const key = ['interviewer-expertise', account.user.id, organizationSlug, initial.personSlug];
  const refresh = useRefreshPhase();
  const save = useMutation({
    mutationKey: ['interviewer-expertise-save', organizationSlug, initial.personSlug],
    meta: { errorDisplay: 'inline' },
    mutationFn: () =>
      interviewersApi.saveExpertise(organizationSlug, initial.personSlug, {
        expectedVersion: saved.version,
        ...values,
        technologies: values.technologies
          .split('\n')
          .map((x) => x.trim())
          .filter(Boolean),
      }),
    onMutate: refresh.newRun,
    onSuccess: async (result, _variables, run) => {
      client.setQueryData(key, result);
      form.reset(fields(result));
      setSaved(result);
      refresh.enter(run);

      await Promise.all([
        client.invalidateQueries({
          queryKey: ['interview-preparation', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['preparation-materials', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['opening-interviewer-pool', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interviewer-candidates', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interviewer-registry', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: [
            'interviewer-expertise-history',
            account.user.id,
            organizationSlug,
            initial.personSlug,
          ],
        }),
      ]);
      onSaved();
    },
  });
  const reload = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: () => interviewersApi.getExpertise(organizationSlug, initial.personSlug),
    onSuccess: (result) => {
      client.setQueryData(key, result);
      form.reset(fields(result));
      setSaved(result);
      save.reset();
    },
  });
  const pending = save.isPending || reload.isPending;
  useUnsavedChanges(dirty || (save.isPending && !refresh.isActive(save)) || reload.isPending);
  return {
    form,
    values,
    dirty,
    pending,
    save,
    reload,
    error: save.error ?? reload.error,
    invalid: values.qualifications.some((x) => !x.maximumLevelKey || !x.rubricFingerprint),
    addCriterion: (reference: { criterionSlug: string; revision: number | string }) => {
      if (values.qualifications.some((x) => x.criterionSlug === reference.criterionSlug)) return;
      form.setFieldValue('qualifications', [
        ...values.qualifications,
        { ...reference, maximumLevelKey: '', rubricFingerprint: '' },
      ]);
    },
    updateQualification: (qualification: Qualification) =>
      form.setFieldValue(
        'qualifications',
        values.qualifications.map((x) =>
          x.criterionSlug === qualification.criterionSlug ? qualification : x,
        ),
      ),
    removeCriterion: (slug: string) =>
      form.setFieldValue(
        'qualifications',
        values.qualifications.filter((x) => x.criterionSlug !== slug),
      ),
    reloadSaved: async () => {
      if (await guard.confirm()) reload.mutate();
    },
  };
}
