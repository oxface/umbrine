import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { SparklesIcon, ScanTextIcon } from 'lucide-react';
import { AssistantPanel } from '@umbrine/assistant';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Objective } from '../roadmap/api';
import {
  assistanceApi,
  type AssistanceField,
  type AssistanceScope,
  type Conversation,
  type Proposal,
} from './api';
import { CoverageReport } from './CoverageReport';

type Props = {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  scope: AssistanceScope;
  disabled: boolean;
  sourceVersion?: string;
  onApplying: (busy: boolean) => void;
  onApplied: (comment: string | null) => Promise<unknown>;
};
export function ObjectiveAssistant(props: Props) {
  const { t } = useTranslation('objectiveAssistance');
  const [open, setOpen] = useState(false);
  const [activated, setActivated] = useState(false);
  // Keep the assistant mounted once opened so unsent instructions survive tab/form navigation.
  return (
    <div className="space-y-4">
      <Button
        variant="outline"
        aria-expanded={open}
        onClick={() => {
          setActivated(true);
          setOpen((value) => !value);
        }}
      >
        {props.scope.kind === 'own' && props.scope.purpose === 'Objective' ? (
          <SparklesIcon aria-hidden="true" />
        ) : (
          <ScanTextIcon aria-hidden="true" />
        )}
        {t(($) =>
          props.scope.kind === 'own' && props.scope.purpose === 'Objective' ? $.assist : $.check,
        )}
      </Button>
      {activated && (
        <div hidden={!open}>
          <AssistantSession {...props} />
        </div>
      )}
    </div>
  );
}

function AssistantSession({
  organizationSlug,
  userId,
  objective,
  scope,
  disabled,
  sourceVersion,
  onApplying,
  onApplied,
}: Props) {
  const { t } = useTranslation('objectiveAssistance');
  const client = useQueryClient();
  const [revoked, setRevoked] = useState(false);
  const purpose = scope.kind === 'assigned' ? 'SubmittedClaim' : scope.purpose;
  const key = [
    'growth-assistance',
    userId,
    organizationSlug,
    objective.slug,
    purpose,
    sourceVersion,
  ];
  const status = useQuery({
    queryKey: [...key, 'status', objective.version],
    queryFn: () => assistanceApi.status(organizationSlug, objective.slug, scope),
    enabled: !revoked,
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const latest = useQuery({
    queryKey: [...key, 'latest', objective.version],
    queryFn: () => assistanceApi.latest(organizationSlug, objective.slug, scope),
    enabled: !revoked,
    refetchOnMount: 'always',
    meta: { errorDisplay: 'inline' },
  });
  const [fresh, setFresh] = useState(false);
  const [selection, setSelection] = useState<AssistanceField[]>([]);
  const [attach, setAttach] = useState(false);
  const denied = [status.error, latest.error].some(isRefused);
  if (denied && !revoked) setRevoked(true);
  useEffect(() => {
    if (!revoked) return;
    const queryKey = ['growth-assistance', userId, organizationSlug, objective.slug];
    void client.cancelQueries({ queryKey }).then(() => client.removeQueries({ queryKey }));
    void client.invalidateQueries({
      queryKey: ['growth-review', userId, organizationSlug, objective.slug, 'workspace'],
    });
  }, [client, revoked, userId, organizationSlug, objective.slug]);
  const conversation =
    fresh || revoked || denied || !latest.isFetchedAfterMount || !status.isFetchedAfterMount
      ? null
      : latest.data;
  const reviewing = conversation?.status === 'review';
  const acceptConversation = async (next: Conversation) => {
    client.setQueryData([...key, 'latest', objective.version], next);
    setFresh(false);
    setSelection([]);
    setAttach(false);
    await client.invalidateQueries({
      queryKey: ['growth-assistance', userId, organizationSlug, objective.slug, purpose],
    });
  };
  const send = useMutation({
    mutationFn: (instruction: string) =>
      reviewing && conversation
        ? assistanceApi.refine(organizationSlug, objective.slug, scope, conversation.id, {
            instruction,
            conversationVersion: conversation.version,
            expectedObjectiveVersion: objective.version,
          })
        : assistanceApi.generate(organizationSlug, objective.slug, scope, {
            instruction,
            expectedObjectiveVersion: objective.version,
          }),
    onSuccess: acceptConversation,
    onError: (error) => {
      if (isRefused(error)) setRevoked(true);
      // A failed turn is retained with a new version; refetch so the next send uses it.
      void client.invalidateQueries({ queryKey: [...key, 'latest', objective.version] });
    },
    meta: { errorDisplay: 'inline' },
  });
  const apply = useMutation({
    mutationFn: async () => {
      if (!conversation) throw new Error('No proposal');
      onApplying(true);
      try {
        const result = await assistanceApi.apply(
          organizationSlug,
          objective.slug,
          scope,
          conversation.id,
          {
            conversationVersion: conversation.version,
            sourceKey: conversation.sourceKey,
            fields: selection,
            attachCoverage: attach,
          },
        );
        await acceptConversation(result.conversation);
        await onApplied(result.reviewComment ?? null);
        await client.invalidateQueries({
          queryKey:
            scope.kind === 'assigned'
              ? ['growth-review', userId, organizationSlug, objective.slug, 'assistance-results']
              : ['growth-assistance-results', userId, organizationSlug, objective.slug],
        });
      } finally {
        onApplying(false);
      }
    },
    onError: (error) => {
      if (isRefused(error)) setRevoked(true);
    },
    meta: { errorDisplay: 'inline' },
  });
  const discard = useMutation({
    mutationFn: async () => {
      if (!conversation) throw new Error('No proposal');
      return assistanceApi.discard(organizationSlug, objective.slug, scope, conversation.id, {
        expectedVersion: conversation.version,
      });
    },
    onSuccess: acceptConversation,
    onError: (error) => {
      if (isRefused(error)) setRevoked(true);
    },
    meta: { errorDisplay: 'inline' },
  });
  const pending = send.isPending || apply.isPending || discard.isPending;
  useUnsavedChanges(pending);
  const blocked =
    revoked ||
    denied ||
    disabled ||
    !status.data?.canGenerate ||
    status.isFetching ||
    latest.isFetching;
  return (
    <div className="space-y-3">
      <p className="text-sm text-muted-foreground">{t(($) => $.help)}</p>
      {disabled && <p className="text-sm text-muted-foreground">{t(($) => $.savedOnly)}</p>}
      <ErrorMessage error={status.error ?? latest.error} />
      <AssistantPanel
        available={status.data?.available ?? false}
        messages={(conversation?.messages ?? []).map((message) => ({
          ...message,
          content: message.proposal ? (
            <ProposalContent
              proposal={message.proposal}
              requirements={conversation?.requirements ?? []}
            />
          ) : undefined,
        }))}
        proposal={
          conversation?.proposal ? (
            <div className="space-y-4">
              <ProposalContent
                proposal={conversation.proposal}
                requirements={conversation.requirements}
              />
              {reviewing && (
                <fieldset className="space-y-3" disabled={pending || blocked}>
                  <legend className="mb-3 text-sm font-medium">{t(($) => $.selectFields)}</legend>
                  {(purpose === 'Objective'
                    ? ([
                        'Title',
                        'Activities',
                        'EvidenceExpectations',
                        'Requirements',
                        'Deadline',
                      ] as const)
                    : (['Narrative'] as const)
                  ).map((field) => (
                    <label key={field} className="flex items-center gap-2 text-sm">
                      <Checkbox
                        checked={selection.includes(field)}
                        onCheckedChange={(checked) =>
                          setSelection((current) =>
                            checked
                              ? [...current, field]
                              : current.filter((item) => item !== field),
                          )
                        }
                      />
                      {t(($) => $[field])}
                    </label>
                  ))}
                  {purpose !== 'Objective' && (
                    <div className="space-y-2">
                      <label className="flex items-center gap-2 text-sm">
                        <Checkbox
                          checked={attach}
                          onCheckedChange={(checked) => setAttach(!!checked)}
                        />
                        {t(($) => $.attach)}
                      </label>
                      <p className="text-xs text-muted-foreground">{t(($) => $.attachHelp)}</p>
                      {attach && purpose === 'Completion' && selection.includes('Narrative') && (
                        <p className="text-xs text-muted-foreground">
                          {t(($) => $.changedDescription)}
                        </p>
                      )}
                    </div>
                  )}
                </fieldset>
              )}
            </div>
          ) : undefined
        }
        pending={pending}
        error={send.error ?? apply.error ?? discard.error}
        reviewing={!!reviewing}
        stale={!!reviewing && (conversation?.isOutdated ?? false)}
        blocked={blocked}
        applyBlocked={!selection.length && !attach}
        onSend={(instruction) => send.mutateAsync(instruction)}
        onApply={() => apply.mutate()}
        onDiscard={() => discard.mutate()}
        onStartFresh={() => {
          setFresh(true);
          setSelection([]);
          setAttach(false);
          send.reset();
          apply.reset();
          discard.reset();
        }}
      />
    </div>
  );
}
function ProposalContent({
  proposal,
  requirements,
}: {
  proposal: Proposal;
  requirements: Conversation['requirements'];
}) {
  const { t } = useTranslation('objectiveAssistance');
  const plan = proposal.objective;
  return plan ? (
    <dl className="space-y-3 text-sm">
      {(['Title', 'Activities', 'EvidenceExpectations'] as const).map((field) => (
        <div key={field}>
          <dt className="font-medium">{t(($) => $[field])}</dt>
          <dd className="whitespace-pre-wrap">
            {field === 'Title'
              ? plan.title
              : field === 'Activities'
                ? plan.activities
                : plan.evidenceExpectations}
          </dd>
        </div>
      ))}
      <div>
        <dt className="font-medium">{t(($) => $.Deadline)}</dt>
        <dd>{plan.dueOn ?? t(($) => $.unchanged)}</dd>
      </div>
      {!!plan.requirements.length && (
        <div>
          <dt className="font-medium">{t(($) => $.Requirements)}</dt>
          <dd>
            {plan.requirements.map((item) => (
              <p key={JSON.stringify(item)}>
                {item.skillSlug} · {item.levelKey} · {item.pointKey}
              </p>
            ))}
          </dd>
        </div>
      )}
    </dl>
  ) : (
    <CoverageReport proposal={proposal} requirements={requirements} />
  );
}

function isRefused(error: Error | null) {
  const status = error && 'status' in error ? error.status : undefined;
  return status === 401 || status === 403 || status === 404;
}
