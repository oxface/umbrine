import { Link } from '@tanstack/react-router';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { useRefreshPhase } from '@umbrine/ui/hooks/use-refresh-phase';
import { api, ApiError } from '../people/api';
import { confirmedHiresApi, type ConfirmedHire } from './api';

export function ConfirmedHirePanel({
  organizationSlug,
  considerationSlug,
  onClose,
}: {
  organizationSlug: string;
  considerationSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const { user } = useAccount();
  const client = useQueryClient();
  const key = ['confirmed-hire', user.id, organizationSlug, considerationSlug];
  const hire = useQuery({
    queryKey: key,
    queryFn: () => confirmedHiresApi.get(organizationSlug, considerationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const people = useQuery({
    queryKey: ['people', user.id, organizationSlug],
    queryFn: () => api.people(organizationSlug),
    enabled:
      !!hire.data &&
      !hire.data.personSlug &&
      !hire.data.sourceCorrectionPending &&
      !hire.data.sourceWithdrawn,
    meta: { errorDisplay: 'inline' },
  });
  const refresh = useRefreshPhase();
  const save = useMutation({
    mutationFn: ({ record, personSlug }: { record: ConfirmedHire; personSlug: string }) =>
      confirmedHiresApi.record(organizationSlug, considerationSlug, {
        expectedVersion: record.version,
        existingPersonSlug: personSlug || null,
      }),
    onMutate: refresh.newRun,
    onSuccess: async (record, _variables, run) => {
      form.reset();
      client.setQueryData(key, record);
      refresh.enter(run);

      await Promise.all([
        client.invalidateQueries({ queryKey: ['confirmed-hires', user.id, organizationSlug] }),
        client.invalidateQueries({ queryKey: ['people', user.id, organizationSlug] }),
      ]);
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey: key });
    },
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { personSlug: '' },
    onSubmit: ({ value }) => {
      const record = hire.data;
      if (
        record &&
        !record.personSlug &&
        !record.sourceCorrectionPending &&
        !record.sourceWithdrawn &&
        people.isSuccess &&
        !save.isPending
      )
        save.mutate({ record, personSlug: value.personSlug });
    },
  });
  const selectedPerson = useSelector(form.store, (state) => state.values.personSlug);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || (save.isPending && !refresh.isActive(save)));
  const candidateName = hire.data?.candidateName.toLocaleLowerCase(locale);
  const personOptions = (people.data ?? [])
    .filter((person) => person.status === 'Registered')
    .map((person) => ({
      value: person.slug,
      name: person.displayName,
      matchesName: person.displayName.toLocaleLowerCase(locale) === candidateName,
    }))
    .sort((left, right) => Number(right.matchesName) - Number(left.matchesName))
    .map(({ value, name, matchesName }) => ({
      value,
      label: matchesName ? t(($) => $['confirmedHires.possibleMatch'], { name }) : name,
    }));

  return (
    <RecordPanel
      title={t(($) => $['confirmedHires.handoff'])}
      onClose={onClose}
      busy={save.isPending}
    >
      <QueryContent state={hire} loading={t(($) => $['confirmedHires.loading'])}>
        {(record) =>
          record ? (
            <section className="grid gap-4">
              <div className="grid gap-1">
                <h3 className="m-0 text-base font-semibold">{record.candidateName}</h3>
                {record.contactEmail && <p className="m-0 text-sm">{record.contactEmail}</p>}
                <p className="m-0 text-sm">
                  {t(($) => $['confirmedHires.opening'])} · {record.openingName}
                </p>
                <p className="m-0 text-sm">
                  {t(($) => $['confirmedHires.start'])} · {record.startOn}
                </p>
              </div>
              {record.sourceWithdrawn && (
                <p role="status" className="m-0 text-sm">
                  {t(($) => $['confirmedHires.withdrawn'])}
                </p>
              )}
              {record.personSlug && record.employmentPeriodId ? (
                <div className="grid gap-3">
                  <p role="status" className="m-0 text-sm font-medium">
                    {t(($) => $['confirmedHires.recorded'])}
                  </p>
                  <div className="flex flex-wrap gap-2">
                    <Link
                      className={buttonVariants({ variant: 'outline' })}
                      to="/organizations/$organizationSlug/people/$personSlug"
                      params={{ organizationSlug, personSlug: record.personSlug }}
                    >
                      {t(($) => $['confirmedHires.openPerson'])}
                    </Link>
                    {!record.sourceWithdrawn && (
                      <>
                        <Link
                          className={buttonVariants({ variant: 'outline' })}
                          to="/organizations/$organizationSlug/people/$personSlug"
                          params={{ organizationSlug, personSlug: record.personSlug }}
                          search={{ tab: 'onboarding' }}
                        >
                          {t(($) => $['confirmedHires.prepareOnboarding'])}
                        </Link>
                        <Link
                          className={buttonVariants({ variant: 'outline' })}
                          to="/organizations/$organizationSlug/probation"
                          params={{ organizationSlug }}
                          search={{
                            person: record.personSlug,
                            period: record.employmentPeriodId,
                            start: record.startOn,
                          }}
                        >
                          {t(($) => $['confirmedHires.prepareProbation'])}
                        </Link>
                      </>
                    )}
                  </div>
                </div>
              ) : record.sourceCorrectionPending ? (
                <p role="status" className="m-0 text-sm">
                  {t(($) => $['confirmedHires.correctionPending'])}
                </p>
              ) : (
                !record.sourceWithdrawn && (
                  <form
                    className="grid gap-3"
                    onSubmit={(event) => {
                      event.preventDefault();
                      void form.handleSubmit();
                    }}
                  >
                    <FieldSelect
                      label={t(($) => $['confirmedHires.person'])}
                      value={selectedPerson}
                      onChange={(personSlug) => form.setFieldValue('personSlug', personSlug)}
                      disabled={save.isPending}
                      loading={people.isPending}
                      options={[
                        { value: '', label: t(($) => $['confirmedHires.createPerson']) },
                        ...personOptions,
                      ]}
                    />
                    <ErrorMessage error={save.error ?? people.error} />
                    <Button
                      type="submit"
                      className="justify-self-start"
                      disabled={save.isPending || !people.isSuccess}
                    >
                      {t(($) => $['confirmedHires.recordEmployment'])}
                    </Button>
                  </form>
                )
              )}
            </section>
          ) : (
            <p className="m-0 text-sm">{t(($) => $['confirmedHires.unavailable'])}</p>
          )
        }
      </QueryContent>
    </RecordPanel>
  );
}
