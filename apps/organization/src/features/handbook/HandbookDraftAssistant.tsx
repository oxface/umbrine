import { useState } from 'react';
import { SparklesIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Markdown } from '@umbrine/ui/components/markdown';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { HandbookPageDraft } from './api';
import { useHandbookDraftAssistant } from './useHandbookDraftAssistant';

export function HandbookDraftAssistant({
  organizationSlug,
  pageSlug,
  open,
  editorMarkdown,
  editorVersion,
  savedVersion,
  onApply,
  onClose,
}: {
  organizationSlug: string;
  pageSlug: string;
  open: boolean;
  editorMarkdown: string;
  editorVersion: HandbookPageDraft['version'];
  savedVersion: HandbookPageDraft['version'];
  onApply: (markdown: string) => void;
  onClose: () => void;
}) {
  const { t } = useTranslation('handbook');
  const [instruction, setInstruction] = useState('');
  const { workspace, send } = useHandbookDraftAssistant(organizationSlug, pageSlug, open);
  useUnsavedChanges(Boolean(instruction.trim()) || send.isPending);

  if (!open) return null;

  const conversation = workspace.data?.conversation;
  const proposal = conversation?.proposedMarkdown;
  const editorOutdated = String(savedVersion) !== String(editorVersion);
  const staleProposal = Boolean(
    conversation &&
    (editorOutdated ||
      String(conversation.pageVersion) !== String(editorVersion) ||
      conversation.editorMarkdown !== editorMarkdown),
  );
  const refining = Boolean(proposal && !staleProposal);
  const ready = !workspace.isFetching && !workspace.isError && !send.isPending;
  const canSend =
    ready && workspace.data?.isConfigured && !editorOutdated && Boolean(instruction.trim());

  return (
    <RecordPanel
      title={t(($) => $.draftWithAi)}
      description={t(($) => $.assistantDescription)}
      onClose={onClose}
      guardClose={false}
      busy={send.isPending}
    >
      {workspace.isPending && <p role="status">{t(($) => $.assistantLoading)}</p>}
      {workspace.data && !workspace.data.isConfigured && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $.assistantUnavailable)}
        </p>
      )}
      {editorOutdated && (
        <p role="alert" className="m-0 text-sm text-destructive">
          {t(($) => $.assistantEditorOutdated)}
        </p>
      )}
      <TextField
        label={t(($) => $[refining ? 'refinementNotes' : 'policyNotes'])}
        description={t(($) => $.assistantPrivateNotes)}
        rows={4}
        maxLength={12_000}
        value={instruction}
        disabled={send.isPending}
        onChange={setInstruction}
      />
      <div className="flex flex-wrap items-center gap-3">
        <Button
          type="button"
          variant="outline"
          disabled={!canSend}
          onClick={() =>
            send.mutate(
              {
                instruction: instruction.trim(),
                editorMarkdown,
                expectedPageVersion: editorVersion,
                expectedConversationVersion: conversation?.version ?? 0,
              },
              { onSuccess: () => setInstruction('') },
            )
          }
        >
          <SparklesIcon aria-hidden="true" />
          {t(($) => $[refining ? 'refineProposal' : 'generateProposal'])}
        </Button>
        {send.isPending && <span role="status">{t(($) => $.assistantGenerating)}</span>}
      </div>
      <ErrorMessage error={workspace.error ?? send.error} />
      {proposal && (
        <section aria-label={t(($) => $.proposal)} className="grid min-w-0 gap-3">
          <h3 className="m-0 text-sm font-semibold">{t(($) => $.proposal)}</h3>
          {staleProposal && !editorOutdated && (
            <p role="status" className="m-0 text-sm text-muted-foreground">
              {t(($) => $.assistantProposalOutdated)}
            </p>
          )}
          <div className="rounded-md border border-border bg-background p-4">
            <Markdown>{proposal}</Markdown>
          </div>
          <Button
            type="button"
            className="justify-self-start"
            disabled={!ready || staleProposal || proposal === editorMarkdown}
            onClick={() => onApply(proposal)}
          >
            {t(($) => $.useInDraft)}
          </Button>
        </section>
      )}
      {conversation && (
        <details className="text-sm">
          <summary className="cursor-pointer font-medium">{t(($) => $.assistantHistory)}</summary>
          <ol className="mt-2 grid list-decimal gap-3 ps-5">
            {conversation.instructions.map((submitted, index) => (
              <li key={index} className="min-w-0 wrap-break-word">
                <p className="m-0 whitespace-pre-wrap">{submitted}</p>
              </li>
            ))}
          </ol>
        </details>
      )}
    </RecordPanel>
  );
}
