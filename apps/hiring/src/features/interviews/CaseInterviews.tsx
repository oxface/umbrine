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
function StartInterview({
  organizationSlug,
  considerationSlug,
}: {
  organizationSlug: string;
  considerationSlug: string;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const navigate = useNavigate();
  const form = useForm({ defaultValues: { sharedContext: '' } });
  const query = useQuery({
    queryKey: ['interview-preparation', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => preparationApi.get(organizationSlug, considerationSlug),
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
      });
    },
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/interviews/$interviewSlug',
        params: { organizationSlug, interviewSlug: record.slug },
      }),
  });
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
        <ErrorMessage error={start.error ?? query.error} />
        <Button
          className="justify-self-start"
          disabled={!ready || start.isPending}
          onClick={() => start.mutate()}
        >
          <PlayIcon aria-hidden="true" />
          {t(($) => $['interviews.start'])}
        </Button>
      </CardContent>
    </Card>
  );
}
