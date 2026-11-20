import { useQuery, useMutation } from '@tanstack/react-query';
import { useForm } from '@tanstack/react-form';
import { useNavigate } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PlayIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { Card, CardHeader, CardTitle, CardContent } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { preparationApi } from '../considerations/preparation/api';
import { interviewsApi } from './api';
import { InterviewsList } from './InterviewsList';
import { InterviewContextFromBrief } from './InterviewContextFromBrief';

export function CaseInterviews({
  organizationSlug,
  considerationSlug,
  editable,
}: {
  organizationSlug: string;
  considerationSlug: string;
  editable: boolean;
}) {
  return (
    <div className="grid gap-6">
      {editable && (
        <StartInterview organizationSlug={organizationSlug} considerationSlug={considerationSlug} />
      )}
      <InterviewsList organizationSlug={organizationSlug} considerationSlug={considerationSlug} />
    </div>
  );
}
export function StartInterview({
  organizationSlug,
  considerationSlug,
  activityKey = 0,
  minimumAssessors = 1,
}: {
  organizationSlug: string;
  considerationSlug: string;
  activityKey?: number;
  minimumAssessors?: number;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const navigate = useNavigate();
  const form = useForm({ defaultValues: { sharedContext: '' } });
  const query = useQuery({
    queryKey: [
      'interview-preparation',
      account.user.id,
      organizationSlug,
      considerationSlug,
      activityKey,
    ],
    queryFn: () => preparationApi.get(organizationSlug, considerationSlug, activityKey),
    meta: { errorDisplay: 'inline' },
  });
  const start = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => {
      if (!query.data) throw new Error(t(($) => $['interviews.preparationRequired']));
      return interviewsApi.start(organizationSlug, considerationSlug, {
        expectedPreparationVersion: query.data.version,
        expectedSourceVersion: query.data.sourceVersion,
        sharedContext: form.state.values.sharedContext,
        activityKey,
      });
    },
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/interviews/$interviewSlug',
        params: { organizationSlug, interviewSlug: record.slug },
      }),
  });
  const preparedPeople = new Set(
    query.data?.sections.flatMap((section) => section.selection.participantIds),
  );
  const preparedNames = query.data?.pool.members
    .filter((member) => preparedPeople.has(member.personId))
    .map((member) => member.displayName)
    .filter(Boolean)
    .join(', ');
  const ready = query.data && Number(query.data.version) > 0 && !query.data.isSourceChanged;
  return (
    <Card>
      <CardHeader>
        <CardTitle>{t(($) => $['interviews.start'])}</CardTitle>
      </CardHeader>
      <CardContent className="grid gap-5">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['interviews.startHelp'])}</p>
        <InterviewContextFromBrief
          organizationSlug={organizationSlug}
          considerationSlug={considerationSlug}
          disabled={start.isPending}
          onUse={(text) => form.setFieldValue('sharedContext', text)}
        />
        <form.Field name="sharedContext">
          {(field) => (
            <FormTextField
              field={field}
              rows={4}
              maxLength={128000}
              label={t(($) => $['interviews.sharedContext'])}
              description={t(($) => $['interviews.contextHelp'])}
              disabled={start.isPending}
            />
          )}
        </form.Field>
        {!ready && !query.isPending && !query.error && (
          <p role="status" className="m-0 text-sm">
            {t(($) => $['interviews.preparationRequired'])}
          </p>
        )}
        {ready && query.data?.hasUnavailableActivityMaterials && (
          <p role="status" className="m-0 text-sm">
            {t(($) => $['workflow.unavailableMaterials'])}
          </p>
        )}
        {ready && query.data?.missingRequiredLibraryQuestion && (
          <p role="status" className="m-0 text-sm">
            {t(($) => $['workflow.missingLibraryQuestion'])}
          </p>
        )}
        {activityKey > 0 && (
          <p className="m-0 text-sm text-muted-foreground">
            {preparedPeople.size >= minimumAssessors && preparedNames
              ? t(($) => $['workflow.startSharing'], { names: preparedNames })
              : t(($) => $['workflow.chooseAssessors'], { count: minimumAssessors })}
          </p>
        )}
        <ErrorMessage error={start.error ?? query.error} />
        <Button
          className="justify-self-start"
          disabled={
            !ready ||
            query.data?.hasUnavailableActivityMaterials ||
            query.data?.missingRequiredLibraryQuestion ||
            (activityKey > 0 && preparedPeople.size < minimumAssessors) ||
            start.isPending
          }
          onClick={() => start.mutate()}
        >
          <PlayIcon aria-hidden="true" />
          {t(($) => $[activityKey > 0 ? 'workflow.startAndShare' : 'interviews.start'])}
        </Button>
      </CardContent>
    </Card>
  );
}
