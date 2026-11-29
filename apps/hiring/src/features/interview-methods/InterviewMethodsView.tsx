import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { HiringSaveControls } from '../shared/HiringSaveControls';
import { useRecordEditor as useHiringRecordEditor } from '@umbrine/ui/hooks/use-record-editor';
import { methodsApi, type MethodProfile, type MethodScope } from './api';

const profiles = [
  { scope: 'organization', title: 'methods.organization', help: 'methods.organizationHelp' },
  { scope: 'personal', title: 'methods.personal', help: 'methods.personalHelp' },
] as const;

export function InterviewMethodsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid gap-6">
      <header className="grid gap-3">
        <h1 className="m-0">{t(($) => $['methods.title'])}</h1>
        <p className="m-0 max-w-3xl text-muted-foreground">{t(($) => $['methods.description'])}</p>
      </header>
      {profiles.map((profile) => (
        <MethodCard key={profile.scope} organizationSlug={organizationSlug} profile={profile} />
      ))}
    </div>
  );
}

function MethodCard({
  organizationSlug,
  profile,
}: {
  organizationSlug: string;
  profile: (typeof profiles)[number];
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const queryKey = ['interview-method', account.user.id, organizationSlug, profile.scope];
  const query = useQuery({
    queryKey,
    queryFn: () => methodsApi.get(organizationSlug, profile.scope),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <Card role="region" aria-label={t(($) => $[profile.title])}>
      <CardContent className="grid gap-4">
        <h2 className="m-0 text-lg font-semibold">{t(($) => $[profile.title])}</h2>
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $[profile.help])}</p>
        <QueryContent state={query} loading={t(($) => $['methods.loading'])}>
          {(record) => (
            <MethodEditor
              key={`${account.user.id}:${organizationSlug}:${profile.scope}`}
              organizationSlug={organizationSlug}
              scope={profile.scope}
              initial={record}
              queryKey={queryKey}
            />
          )}
        </QueryContent>
      </CardContent>
    </Card>
  );
}

function MethodEditor({
  organizationSlug,
  scope,
  initial,
  queryKey,
}: {
  organizationSlug: string;
  scope: MethodScope;
  initial: MethodProfile;
  queryKey: string[];
}) {
  const { t } = useTranslation('hiring');
  const editor = useHiringRecordEditor({
    initial,
    editable: initial.canEdit,
    queryKey,
    historyKey: [...queryKey, 'history'],
    valuesOf: (record) => ({ instructions: record.instructions }),
    saveRecord: (values, record) =>
      methodsApi.save(organizationSlug, scope, { ...values, expectedVersion: record.version }),
    loadRecord: () => methodsApi.get(organizationSlug, scope),
  });
  const error = editor.save.error ?? editor.reload.error;
  return (
    <div className="grid gap-4">
      <ErrorMessage error={error} />
      <editor.form.Field name="instructions">
        {(field) => (
          <FormTextField
            field={field}
            label={t(($) => $['methods.instructions'])}
            rows={6}
            maxLength={16000}
            disabled={!editor.editable}
          />
        )}
      </editor.form.Field>
      {!editor.editable && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['methods.readOnly'])}</p>
      )}
      {editor.editable && (
        <HiringSaveControls
          dirty={editor.dirty}
          pending={editor.pending}
          error={error}
          onRetry={editor.retry}
          onDiscard={() => editor.reload.mutate()}
          savedLabel={t(($) => $['methods.saved'])}
        />
      )}
    </div>
  );
}
