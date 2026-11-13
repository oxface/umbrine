import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { EditorStatus } from '@/shared/EditorStatus';
import { useRoadmapAccess } from '../roadmap/useRoadmapAccess';
import { assessmentApi, type Assessment } from './api';
import { AssessmentContent } from './AssessmentContent';
import { AssessmentActions } from './AssessmentActions';
import { AssessmentChanges } from './AssessmentChanges';
import { useAssessmentEditor } from './useAssessmentEditor';
export function AssessmentDetailView({
  organizationSlug,
  assessmentSlug,
}: {
  organizationSlug: string;
  assessmentSlug: string;
}) {
  const { t } = useTranslation('assessmentHistory');
  const access = useRoadmapAccess(organizationSlug);
  const query = useQuery({
    queryKey: ['growth-assessment', access.userId, organizationSlug, assessmentSlug],
    queryFn: () => assessmentApi.get(organizationSlug, assessmentSlug),
    enabled: access.allowed,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="min-w-0 space-y-6">
      <Link to="/organizations/$organizationSlug/assessment-history" params={{ organizationSlug }}>
        {t(($) => $.title)}
      </Link>
      <ErrorMessage error={access.query.error ?? query.error} />
      {!access.query.isPending && !access.query.error && !access.allowed && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {access.allowed && query.data && (
        <AssessmentEditor
          key={`${access.userId}:${organizationSlug}:${assessmentSlug}`}
          organizationSlug={organizationSlug}
          userId={access.userId}
          initial={query.data}
        />
      )}
    </div>
  );
}
function AssessmentEditor({
  organizationSlug,
  userId,
  initial,
}: {
  organizationSlug: string;
  userId: string;
  initial: Assessment;
}) {
  const { t } = useTranslation('assessmentHistory');
  const editor = useAssessmentEditor(organizationSlug, userId, initial);
  return (
    <>
      <h1 className="wrap-break-word">{editor.values.content.title || t(($) => $.untitled)}</h1>
      <p className="text-sm">{t(($) => $.sourceBoundary)}</p>
      <EditorStatus
        dirty={editor.dirty}
        pending={editor.pending}
        saveError={editor.save.error}
        error={editor.error}
        retry={editor.retry}
        reload={() => {
          editor.action.reset();
          editor.reload.mutate();
        }}
      />
      <fieldset disabled={editor.reload.isPending || editor.action.isPending} className="min-w-0">
        <AssessmentContent
          content={editor.values.content}
          comparisons={editor.record.comparisons}
          editable={editor.editable}
          onChange={(content) => editor.form.setFieldValue('content', content)}
        />
      </fieldset>
      <AssessmentActions
        record={editor.record}
        disabled={editor.dirty || editor.pending || !!editor.error}
        onAction={(reason) => editor.action.mutate(reason)}
      />
      <AssessmentChanges
        organizationSlug={organizationSlug}
        userId={userId}
        assessmentSlug={initial.slug}
      />
    </>
  );
}
