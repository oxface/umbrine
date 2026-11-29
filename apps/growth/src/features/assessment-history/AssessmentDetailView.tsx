import { ContextHelp } from '@umbrine/app-shell/help';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { AssessmentReadiness } from './AssessmentReadiness';
import { Badge } from '@umbrine/ui/components/badge';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { EditorStatus } from '@umbrine/growth-objective-work';
import { useRoadmapAccess } from '../roadmap/useRoadmapAccess';
import { assessmentApi, type Assessment } from './api';
import { AssessmentContent } from './AssessmentContent';
import { AssessmentActions } from './AssessmentActions';
import { AssessmentChanges } from './AssessmentChanges';
import { HistoricalBaselineRequests } from './HistoricalBaselineRequests';
import { useAssessmentEditor } from './useAssessmentEditor';
export type AssessmentTab = 'overview' | 'skills' | 'conclusions' | 'baseline' | 'history';
export function AssessmentDetailView({
  organizationSlug,
  assessmentSlug,
  tab = 'overview',
  selectedSkill,
  onTabChange,
  onSelectSkill,
}: {
  organizationSlug: string;
  assessmentSlug: string;
  tab?: AssessmentTab;
  selectedSkill?: string;
  onTabChange: (tab: AssessmentTab) => void;
  onSelectSkill: (key?: string) => void;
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
      <ErrorMessage error={access.query.error} />
      {!access.query.isPending && !access.query.error && !access.allowed && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && (
        <QueryContent state={query} loading={t(($) => $.loading)}>
          {(record) => (
            <AssessmentEditor
              key={`${access.userId}:${organizationSlug}:${assessmentSlug}`}
              organizationSlug={organizationSlug}
              userId={access.userId}
              initial={record}
              tab={tab}
              selectedSkill={selectedSkill}
              onTabChange={onTabChange}
              onSelectSkill={onSelectSkill}
            />
          )}
        </QueryContent>
      )}
    </div>
  );
}
function AssessmentEditor({
  organizationSlug,
  userId,
  initial,
  tab,
  selectedSkill,
  onTabChange,
  onSelectSkill,
}: {
  organizationSlug: string;
  userId: string;
  initial: Assessment;
  tab: AssessmentTab;
  selectedSkill?: string;
  onTabChange: (tab: AssessmentTab) => void;
  onSelectSkill: (key?: string) => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const editor = useAssessmentEditor(organizationSlug, userId, initial);
  return (
    <>
      <div className="flex items-start gap-2">
        <h1 className="wrap-break-word">{editor.values.content.title || t(($) => $.untitled)}</h1>
        <ContextHelp
          label={t(($) => $.title)}
          article="growth/assessment-history"
          section="record"
        />
      </div>
      <p className="text-sm">{t(($) => $.sourceBoundary)}</p>
      {(editor.editable || editor.pending || editor.error) && (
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
      )}
      <div className="flex flex-wrap gap-2">
        <Badge variant="outline">{t(($) => $[editor.record.state])}</Badge>
        <Badge variant="secondary">
          {t(($) => $.skillCount, { count: editor.values.content.skills.length })}
        </Badge>
      </div>
      {editor.editable && (
        <AssessmentReadiness
          content={editor.values.content}
          tab={tab}
          selectedSkill={selectedSkill}
          onTabChange={onTabChange}
          onSelectSkill={onSelectSkill}
        />
      )}
      <RecordTabs
        label={t(($) => $.title)}
        value={tab}
        onValueChange={(value) => onTabChange(value as AssessmentTab)}
        items={[
          {
            value: 'overview',
            label: t(($) => $.overviewTab),
            content: (
              <AssessmentContent
                section="overview"
                content={editor.values.content}
                comparisons={editor.record.comparisons}
                editable={editor.editable && !editor.reload.isPending && !editor.action.isPending}
                onChange={(content) => editor.form.setFieldValue('content', content)}
              />
            ),
          },
          {
            value: 'skills',
            label: t(($) => $.skillsTab),
            count: editor.values.content.skills.length,
            content: (
              <AssessmentContent
                section="skills"
                selectedSkill={selectedSkill}
                onSelectSkill={onSelectSkill}
                content={editor.values.content}
                comparisons={editor.record.comparisons}
                editable={editor.editable && !editor.reload.isPending && !editor.action.isPending}
                onChange={(content) => editor.form.setFieldValue('content', content)}
              />
            ),
          },
          {
            value: 'conclusions',
            label: t(($) => $.conclusionsTab),
            count: editor.values.content.conclusions.length,
            content: (
              <AssessmentContent
                section="conclusions"
                content={editor.values.content}
                comparisons={editor.record.comparisons}
                editable={editor.editable && !editor.reload.isPending && !editor.action.isPending}
                onChange={(content) => editor.form.setFieldValue('content', content)}
              />
            ),
          },
          {
            value: 'baseline',
            label: t(($) => $.baselineTab),
            content: (
              <HistoricalBaselineRequests
                organizationSlug={organizationSlug}
                assessment={editor.record}
                disabled={
                  editor.pending || editor.dirty || editor.action.isPending || !!editor.error
                }
              />
            ),
          },
          {
            value: 'history',
            label: t(($) => $.history),
            content: (
              <AssessmentChanges
                expanded
                organizationSlug={organizationSlug}
                userId={userId}
                assessmentSlug={initial.slug}
              />
            ),
          },
        ]}
      />
      <AssessmentActions
        record={editor.record}
        disabled={editor.dirty || editor.pending || !!editor.error}
        onAction={(reason) => editor.action.mutate(reason)}
      />
    </>
  );
}
