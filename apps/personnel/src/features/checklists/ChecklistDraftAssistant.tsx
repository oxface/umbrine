import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { TextField } from '@umbrine/ui/components/text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { checklistApi, type ChecklistAddress, type ChecklistCase } from './api';

export function ChecklistDraftAssistant({
  address,
  item,
  open,
  titles,
  onApply,
}: {
  address: ChecklistAddress;
  item: ChecklistCase;
  open: boolean;
  titles: string[];
  onApply: (titles: string[]) => void;
}) {
  const { t } = useTranslation('personnel');
  const { user } = useAccount();
  const client = useQueryClient();
  const api = checklistApi(address);
  const key = ['checklist-draft-assistant', user.id, address.organizationSlug, item.id];
  const query = useQuery({
    queryKey: key,
    queryFn: api.readAssistant,
    enabled: open,
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
  const [instruction, setInstruction] = useState('');
  const conversation = query.data?.conversation;
  const stale = Boolean(conversation && String(conversation.caseVersion) !== String(item.version));
  const latest = conversation?.turns.at(-1);
  const existing = new Set(titles.map((title) => title.trim().toLocaleLowerCase()));
  const suggestions = (latest?.suggestions ?? []).filter(
    (title) => !existing.has(title.toLocaleLowerCase()),
  );
  const send = useMutation({
    mutationFn: (startFresh: boolean) =>
      api.sendInstruction({
        instruction: instruction.trim(),
        expectedCaseVersion: item.version,
        expectedConversationVersion: conversation?.version ?? 0,
        startFresh,
      }),
    onSuccess: async (workspace) => {
      await client.cancelQueries({ queryKey: key });
      client.setQueryData(key, workspace);
      setInstruction('');
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409)
        return client.invalidateQueries({ queryKey: key });
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(Boolean(instruction.trim() || send.isPending));

  const canSend =
    query.data?.isConfigured &&
    !query.isFetching &&
    !send.isPending &&
    Boolean(instruction.trim()) &&
    titles.length < 30;
  const canApply = !stale && suggestions.length > 0 && titles.length + suggestions.length <= 30;

  return (
    <section
      aria-label={t(($) => $['checklistAssistant.title'])}
      className="grid min-w-0 gap-3 rounded-lg border border-border bg-muted/30 p-4"
    >
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['checklistAssistant.help'])}</p>
      {query.isPending && <p role="status">{t(($) => $['checklistAssistant.loading'])}</p>}
      {query.data && !query.data.isConfigured && (
        <div className="flex flex-wrap items-center gap-2">
          <p className="m-0 text-sm">{t(($) => $['checklistAssistant.unavailable'])}</p>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={query.isFetching}
            onClick={() => void query.refetch()}
          >
            {t(($) => $['checklistAssistant.refreshAvailability'])}
          </Button>
        </div>
      )}
      {latest && (
        <div className="grid gap-2 rounded-md border border-border bg-background p-3">
          <p className="m-0 wrap-break-word text-sm text-muted-foreground">{latest.instruction}</p>
          <h4 className="m-0 text-sm font-medium">
            {t(($) => $['checklistAssistant.suggestions'])}
          </h4>
          {suggestions.length > 0 ? (
            <ul className="m-0 list-disc ps-5 text-sm">
              {suggestions.map((title) => (
                <li key={title} className="wrap-break-word">
                  {title}
                </li>
              ))}
            </ul>
          ) : (
            <p className="m-0 text-sm">{t(($) => $['checklistAssistant.noSuggestions'])}</p>
          )}
          {stale && <p className="m-0 text-sm">{t(($) => $['checklistAssistant.stale'])}</p>}
          <Button
            type="button"
            variant="outline"
            className="w-fit"
            disabled={!canApply || send.isPending}
            onClick={() => onApply(suggestions)}
          >
            {t(($) => $['checklistAssistant.useSuggestions'])}
          </Button>
        </div>
      )}
      {conversation && conversation.turns.length > 1 && (
        <details className="text-sm">
          <summary className="cursor-pointer">
            {t(($) => $['checklistAssistant.earlierTurns'])}
          </summary>
          <ol className="grid gap-2 ps-5">
            {conversation.turns.slice(0, -1).map((turn, index) => (
              <li key={index} className="wrap-break-word">
                <p className="m-0">{turn.instruction}</p>
                <ul className="ps-5 text-muted-foreground">
                  {turn.suggestions.map((title) => (
                    <li key={title}>{title}</li>
                  ))}
                </ul>
              </li>
            ))}
          </ol>
        </details>
      )}
      <TextField
        label={t(($) => $['checklistAssistant.instructions'])}
        rows={3}
        maxLength={4000}
        value={instruction}
        disabled={!query.data?.isConfigured || send.isPending}
        onChange={setInstruction}
      />
      {send.isPending && <p role="status">{t(($) => $['checklistAssistant.generating'])}</p>}
      <div className="flex flex-wrap gap-2">
        <Button
          type="button"
          variant="outline"
          disabled={!canSend}
          onClick={() => send.mutate(stale)}
        >
          {t(
            ($) =>
              $[
                conversation && !stale ? 'checklistAssistant.refine' : 'checklistAssistant.generate'
              ],
          )}
        </Button>
        {conversation && !stale && (
          <Button
            type="button"
            variant="ghost"
            disabled={!canSend}
            onClick={() => send.mutate(true)}
          >
            {t(($) => $['checklistAssistant.startFresh'])}
          </Button>
        )}
      </div>
      <ErrorMessage error={query.error ?? send.error} />
    </section>
  );
}
