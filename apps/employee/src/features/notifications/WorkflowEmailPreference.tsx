import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { workflowEmailPreferences } from './api';

export function WorkflowEmailPreference({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = ['workflow-email-preference', user.id, organizationSlug];
  const preference = useQuery({
    queryKey,
    queryFn: () => workflowEmailPreferences.get(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const save = useMutation({
    mutationFn: (enabled: boolean) => workflowEmailPreferences.save(organizationSlug, enabled),
    onSuccess: (saved) => client.setQueryData(queryKey, saved),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <QueryContent state={preference} loading={t(($) => $.workflowEmailPreferenceLoading)}>
      {({ emailEnabled }) => (
        <section className="grid max-w-4xl gap-2 rounded-xl border border-border bg-card p-4">
          <label className="flex w-fit items-center gap-2 text-sm font-medium">
            <Checkbox
              checked={emailEnabled}
              disabled={save.isPending}
              onCheckedChange={(checked) => save.mutate(checked)}
            />
            {t(($) => $.workflowEmailPreference)}
          </label>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $.workflowEmailPreferenceExplanation)}
          </p>
          <ErrorMessage error={save.error} />
          {save.isSuccess && (
            <SaveStatus state="saved" label={t(($) => $.workflowEmailPreferenceSaved)} />
          )}
        </section>
      )}
    </QueryContent>
  );
}
