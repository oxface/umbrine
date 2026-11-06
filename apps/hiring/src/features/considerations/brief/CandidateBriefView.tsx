import { ScreeningDecisionPanel } from '../screening/ScreeningDecisionPanel';
import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { AssistantWorkspace } from '@umbrine/assistant';
import { briefApi, type CandidateBrief } from './api';
import { useCandidateBriefEditor } from './useCandidateBriefEditor';
import { CandidateBriefDefinition } from './CandidateBriefDefinition';
import { CandidateBriefAssistant } from './CandidateBriefAssistant';
export function CandidateBriefView({
  organizationSlug,
  considerationSlug,
  editable,
  contextPending,
  onPendingChange,
}: {
  organizationSlug: string;
  considerationSlug: string;
  editable: boolean;
  contextPending: boolean;
  onPendingChange: (pending: boolean) => void;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: ['candidate-brief', account.user.id, organizationSlug, considerationSlug],
    queryFn: () => briefApi.get(organizationSlug, considerationSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-3">
      {contextPending && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $['brief.contextPending'])}
        </p>
      )}
      <QueryContent state={query} loading={t(($) => $['brief.loading'])}>
        {(record) => (
          <BriefRecord
            organizationSlug={organizationSlug}
            initial={record}
            editable={editable && !record.isArchived && !contextPending}
            contextPending={contextPending}
            onPendingChange={onPendingChange}
          />
        )}
      </QueryContent>
    </div>
  );
}
function BriefRecord({
  organizationSlug,
  initial,
  editable,
  contextPending,
  onPendingChange,
}: {
  organizationSlug: string;
  initial: CandidateBrief;
  editable: boolean;
  contextPending: boolean;
  onPendingChange: (pending: boolean) => void;
}) {
  const { t } = useTranslation('hiring');
  const editor = useCandidateBriefEditor(organizationSlug, initial, editable);
  useEffect(() => {
    onPendingChange(editor.dirty || editor.pending || !!editor.save.error);
  }, [editor.dirty, editor.pending, editor.save.error, onPendingChange]);
  const definition = <CandidateBriefDefinition editor={editor} />;
  return (
    <div className="grid gap-6">
      <ScreeningDecisionPanel
        organizationSlug={organizationSlug}
        considerationSlug={initial.considerationSlug}
        briefVersion={editor.record.version}
        briefSourceVersion={editor.record.sourceVersion}
        blocked={contextPending || editor.dirty || editor.pending || !!editor.save.error}
      />
      {editable ? (
        <AssistantWorkspace
          definitionLabel={t(($) => $['brief.title'])}
          definition={definition}
          assistant={
            <CandidateBriefAssistant organizationSlug={organizationSlug} editor={editor} />
          }
        />
      ) : (
        definition
      )}
    </div>
  );
}
