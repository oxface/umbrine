import { Link, useNavigate } from '@tanstack/react-router';
import { useForm, useSelector } from '@tanstack/react-form';
import { ArrowLeftIcon, UserMinusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { candidateOptions } from '../projects/candidate-options';
import {
  expertsApi,
  type ExpertCandidate,
  type PublishExpertOpportunity,
  type SendExpertRequest,
} from './api';
import { ExpertCriteriaFields, expertCriteria, type CriteriaDraft } from './ExpertCriteriaFields';
import { ExpertSchedulePanel } from './ExpertSchedulePanel';
import { FindExperts } from './FindExperts';
import { useExpertRequestMutation } from './useExpertRequests';

type RequestValues = {
  delivery: 'Direct' | PublishExpertOpportunity['audience'];
  interestDeadline: string;
  title: string;
  description: string;
  startsOn: string;
  endsOn: string;
  expectedHours: string;
  effortCadence: NonNullable<SendExpertRequest['expectedEffort']>['cadence'];
  people: ExpertCandidate[];
  criteria: CriteriaDraft;
};

export function NewExpertRequest({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const navigate = useNavigate();
  const save = useExpertRequestMutation(
    organizationSlug,
    (body: SendExpertRequest | PublishExpertOpportunity) =>
      'audience' in body
        ? expertsApi.publish(organizationSlug, body)
        : expertsApi.send(organizationSlug, body),
  );
  const defaultValues: RequestValues = {
    delivery: 'Direct',
    interestDeadline: '',
    title: '',
    description: '',
    startsOn: '',
    endsOn: '',
    expectedHours: '',
    effortCadence: 'Total',
    people: [],
    criteria: { technologies: '', deploymentContext: '', preferredProvider: '' },
  };
  const form = useForm({
    defaultValues,
    onSubmit: async ({ value }) => {
      if (value.delivery !== 'Organization' && value.people.length === 0) return;
      try {
        const body = {
          title: value.title.trim(),
          description: value.description.trim(),
          startsOn: value.startsOn,
          endsOn: value.endsOn,
          criteria: expertCriteria(value.criteria),
          expectedEffort: value.expectedHours
            ? { hours: Number(value.expectedHours), cadence: value.effortCadence }
            : null,
          personIds:
            value.delivery === 'Organization' ? [] : value.people.map((person) => person.personId),
        } satisfies SendExpertRequest;
        const result = await save.mutateAsync(
          value.delivery === 'Direct'
            ? body
            : {
                ...body,
                audience: value.delivery,
                interestDeadline: value.interestDeadline,
              },
        );
        form.reset();
        await navigate({
          to: '/organizations/$organizationSlug/expert-requests/$requestId',
          params: { organizationSlug, requestId: result.id },
          ignoreBlocker: true,
        });
      } catch {
        // The inline error stays with the proposed request and recipients.
      }
    },
  });
  const values = useSelector(form.store, (state) => state.values);
  const isOpportunity = values.delivery !== 'Direct';
  const needsPeople = values.delivery !== 'Organization';
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || save.isPending);

  const recipients = candidateOptions(
    values.people.map(({ personId, displayName, personSlug }) => ({
      id: personId,
      displayName,
      slug: personSlug,
    })),
    ({ displayName, slug }) =>
      t(($) => $.personWithAddress, { person: displayName, address: slug }),
  );

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/expert-requests"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 w-fit items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.expertRequests)}
      </Link>
      <h1 className="m-0">{t(($) => $.newExpertRequest)}</h1>
      <div className="grid w-full min-w-0 max-w-4xl gap-6">
        <FieldSelect
          label={t(($) => $.expertDelivery)}
          labelSize="sm"
          value={values.delivery}
          options={[
            { value: 'Direct', label: t(($) => $.expertDirectDelivery) },
            { value: 'SelectedPeople', label: t(($) => $.expertSelectedDelivery) },
            { value: 'Organization', label: t(($) => $.expertOrganizationDelivery) },
          ]}
          onChange={(value) =>
            form.setFieldValue(
              'delivery',
              value === 'Organization' || value === 'SelectedPeople' ? value : 'Direct',
            )
          }
          disabled={save.isPending}
        />
        {needsPeople && (
          <FindExperts
            organizationSlug={organizationSlug}
            criteria={values.criteria}
            onCriteriaChange={(criteria) => form.setFieldValue('criteria', criteria)}
            selected={values.people}
            onChange={(people) => form.setFieldValue('people', people)}
            disabled={save.isPending}
          />
        )}
        {!needsPeople && (
          <ExpertCriteriaFields
            criteria={values.criteria}
            onChange={(criteria) => form.setFieldValue('criteria', criteria)}
            disabled={save.isPending}
          />
        )}
        <form
          className="grid min-w-0 gap-4 rounded-xl border border-border bg-card p-4"
          aria-label={t(($) => $.expertRequestDetails)}
          onSubmit={(event) => {
            event.preventDefault();
            if (!save.isPending) void form.handleSubmit();
          }}
        >
          <h2 className="m-0 text-lg font-semibold">{t(($) => $.expertRequestDetails)}</h2>
          {needsPeople && (
            <div className="grid gap-2">
              <h3 className="m-0 text-sm font-medium">
                {t(($) => $[isOpportunity ? 'expertAudience' : 'expertRecipients'])}
              </h3>
              {recipients.length ? (
                <ul className="m-0 flex list-none flex-wrap gap-2 p-0">
                  {recipients.map(({ value, label }) => (
                    <li key={value}>
                      <Button
                        size="sm"
                        type="button"
                        variant="secondary"
                        disabled={save.isPending}
                        aria-label={t(($) => $.removeExpert, { name: label })}
                        onClick={() =>
                          form.setFieldValue(
                            'people',
                            values.people.filter((person) => person.personId !== value),
                          )
                        }
                      >
                        <UserMinusIcon aria-hidden="true" />
                        {label}
                      </Button>
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $[isOpportunity ? 'expertNoAudience' : 'noExpertRecipients'])}
                </p>
              )}
            </div>
          )}
          <form.Field
            name="title"
            validators={{
              onSubmit: ({ value }) => (value.trim() ? undefined : t(($) => $.expertTitleRequired)),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.expertRequestTitle)}
                maxLength={200}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          <form.Field
            name="description"
            validators={{
              onSubmit: ({ value }) =>
                value.trim() ? undefined : t(($) => $.expertDescriptionRequired),
            }}
          >
            {(field) => (
              <FormTextField
                field={field}
                label={t(($) => $.expertRequestDescription)}
                rows={4}
                maxLength={2000}
                disabled={save.isPending}
              />
            )}
          </form.Field>
          <div className="grid gap-3 sm:grid-cols-2">
            <form.Field
              name="startsOn"
              validators={{
                onSubmit: ({ value }) => (value ? undefined : t(($) => $.expertDateRequired)),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.startDate)}
                  type="date"
                  disabled={save.isPending}
                />
              )}
            </form.Field>
            <form.Field
              name="endsOn"
              validators={{
                onSubmit: ({ value }) =>
                  value && value >= values.startsOn ? undefined : t(($) => $.expertEndInvalid),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.endDate)}
                  type="date"
                  min={values.startsOn}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
          </div>
          <div className="grid items-start gap-3 sm:grid-cols-2">
            <form.Field
              name="expectedHours"
              validators={{
                onSubmit: ({ value }) =>
                  !value || (Number.isFinite(Number(value)) && Number(value) > 0)
                    ? undefined
                    : t(($) => $.expertEffortInvalid),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.expertEffortHours)}
                  description={t(($) => $.expertEffortPerPerson)}
                  type="number"
                  step="any"
                  disabled={save.isPending}
                />
              )}
            </form.Field>
            <form.Field name="effortCadence">
              {(field) => (
                <FieldSelect
                  label={t(($) => $.expertEffortPeriod)}
                  labelSize="sm"
                  value={field.state.value}
                  options={[
                    { value: 'Total', label: t(($) => $.expertEffortTotalOption) },
                    { value: 'Weekly', label: t(($) => $.expertEffortWeeklyOption) },
                  ]}
                  onChange={(value) => field.handleChange(value === 'Weekly' ? 'Weekly' : 'Total')}
                  disabled={save.isPending || !values.expectedHours}
                />
              )}
            </form.Field>
          </div>
          {isOpportunity && (
            <form.Field
              name="interestDeadline"
              validators={{
                onSubmit: ({ value }) =>
                  value && value <= values.endsOn ? undefined : t(($) => $.expertDeadlineBeforeEnd),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  type="date"
                  max={values.endsOn}
                  label={t(($) => $.expertInterestDeadline)}
                  disabled={save.isPending}
                />
              )}
            </form.Field>
          )}
          {needsPeople && (
            <ExpertSchedulePanel
              organizationSlug={organizationSlug}
              people={values.people}
              startsOn={values.startsOn}
              endsOn={values.endsOn}
            />
          )}
          <ErrorMessage error={save.error} />
          <Button
            type="submit"
            className="w-fit"
            disabled={save.isPending || (needsPeople && values.people.length === 0)}
          >
            {t(($) => $[isOpportunity ? 'expertPublish' : 'sendExpertRequest'])}
          </Button>
        </form>
      </div>
    </PageLayout>
  );
}
