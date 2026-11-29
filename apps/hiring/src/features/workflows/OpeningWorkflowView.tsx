import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogTitle,
} from '@umbrine/ui/components/alert-dialog';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useHiringPermissions } from '../../shared/access/useHiringPermissions';
import {
  openingWorkflowKey,
  workflowsApi,
  type OpeningWorkflow,
  type WorkflowTemplate,
} from './api';
import { WorkflowStages } from './WorkflowStages';
import { WorkflowBlueprintEditor } from './WorkflowBlueprintEditor';
import { WorkflowTemplateEditor } from './WorkflowTemplateEditor';

type Adoption = { template: WorkflowTemplate; expectedVersion: OpeningWorkflow['version'] };

const templateKey = (template: WorkflowTemplate) => `${template.id}:${template.revision}`;

export function OpeningWorkflowView({
  organizationSlug,
  openingSlug,
  canMaintain,
  authoringPending,
}: {
  organizationSlug: string;
  openingSlug: string;
  canMaintain: boolean;
  authoringPending: boolean;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const client = useQueryClient();
  const permissions = useHiringPermissions(organizationSlug);
  const [choice, setChoice] = useState<WorkflowTemplate>();
  const [confirmChange, setConfirmChange] = useState<Adoption>();
  const [blueprint, setBlueprint] = useState<{
    stage: number;
    interview: number;
    plan: OpeningWorkflow;
  }>();
  const [editing, setEditing] = useState<{ template?: WorkflowTemplate }>();
  const key = openingWorkflowKey(account.user.id, organizationSlug, openingSlug);
  const templatesKey = ['workflow-templates', account.user.id, organizationSlug];
  const workflow = useQuery({
    queryKey: key,
    queryFn: async () => (await workflowsApi.opening(organizationSlug, openingSlug)) ?? null,
    meta: { errorDisplay: 'inline' },
  });
  const templates = useQuery({
    queryKey: templatesKey,
    queryFn: () => workflowsApi.templates(organizationSlug),
    enabled: canMaintain,
    meta: { errorDisplay: 'inline' },
  });
  const current = workflow.data?.template;
  const selected = choice ?? current;
  const changing = selected && (!current || templateKey(selected) !== templateKey(current));
  const options = templates.data ?? [];
  const displayed =
    current && !options.some((item) => templateKey(item) === templateKey(current))
      ? [current, ...options]
      : options;
  const publishedSelection =
    selected && options.find((item) => templateKey(item) === templateKey(selected));
  const adopt = useMutation({
    mutationFn: ({ template, expectedVersion }: Adoption) =>
      workflowsApi.adopt(organizationSlug, openingSlug, {
        templateId: template.id,
        revision: template.revision,
        expectedVersion,
      }),
    meta: { errorDisplay: 'inline' },
    onSuccess: (value) => {
      client.setQueryData(key, value);
      setChoice(undefined);
    },
  });
  return (
    <section className="grid gap-5">
      {canMaintain && (
        <div className="flex flex-wrap items-end gap-3">
          <FieldSelect
            label={t(($) => $['workflow.template'])}
            value={selected ? templateKey(selected) : ''}
            onChange={(value) => setChoice(displayed.find((item) => templateKey(item) === value))}
            disabled={adopt.isPending}
            options={[
              { value: '', label: t(($) => $['workflow.choose']) },
              ...displayed.map((item) => ({
                value: templateKey(item),
                label: `${item.name} · ${item.revision}`,
              })),
            ]}
            loading={templates.isPending}
            error={templates.error}
            onRetry={() => void templates.refetch()}
          />
          <Button
            disabled={!changing || !workflow.isSuccess || adopt.isPending || authoringPending}
            onClick={() => {
              if (!selected) return;
              const request = { template: selected, expectedVersion: workflow.data?.version ?? 0 };
              if (current) setConfirmChange(request);
              else adopt.mutate(request);
            }}
          >
            {t(($) => $['workflow.adopt'])}
          </Button>
          {permissions.canMaintain && (
            <Button variant="outline" onClick={() => setEditing({})}>
              {t(($) => $['workflow.newTemplate'])}
            </Button>
          )}
          {permissions.canMaintain && publishedSelection && (
            <Button variant="outline" onClick={() => setEditing({ template: publishedSelection })}>
              {t(($) => $['workflow.newRevision'])}
            </Button>
          )}
        </div>
      )}
      <div className="flex items-start gap-2">
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $['workflow.templateHelp'])}</p>
        <ContextHelp
          article="hiring/progression"
          section="template"
          label={t(($) => $['workflow.template'])}
        />
      </div>
      <ErrorMessage error={adopt.error} />
      <AlertDialog
        open={!!confirmChange}
        onOpenChange={(open) => {
          if (!open) setConfirmChange(undefined);
        }}
      >
        <AlertDialogContent>
          <AlertDialogTitle>{t(($) => $['workflow.replaceTemplate'])}</AlertDialogTitle>
          <AlertDialogDescription>
            {t(($) => $['workflow.replaceTemplateHelp'])}
          </AlertDialogDescription>
          <AlertDialogFooter>
            <AlertDialogCancel>{t(($) => $['workflow.keepTemplate'])}</AlertDialogCancel>
            <AlertDialogAction
              disabled={authoringPending}
              onClick={() => {
                if (confirmChange) adopt.mutate(confirmChange);
              }}
            >
              {t(($) => $['workflow.replaceTemplate'])}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
      <QueryContent state={workflow} loading={t(($) => $['workflow.loading'])}>
        {(plan) =>
          plan ? (
            <div className="grid gap-4">
              <p className="m-0 font-medium">
                {plan.template.name} ·{' '}
                {t(($) => $['workflow.revision'], { revision: plan.template.revision })}
              </p>
              <WorkflowStages
                stages={plan.template.stages}
                onEditBlueprint={
                  canMaintain && !authoringPending
                    ? (stage, interview) => setBlueprint({ stage, interview, plan })
                    : undefined
                }
              />
              {blueprint && (
                <WorkflowBlueprintEditor
                  organizationSlug={organizationSlug}
                  openingSlug={openingSlug}
                  plan={blueprint.plan}
                  position={blueprint}
                  onClose={() => setBlueprint(undefined)}
                  onSaved={(value) => {
                    client.setQueryData(key, value);
                    setBlueprint(undefined);
                  }}
                />
              )}
              {plan.unmatchedCriteria.length > 0 && (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['workflow.unmatched'], {
                    criteria: plan.unmatchedCriteria.join(', '),
                  })}
                </p>
              )}
              {plan.uncoveredCriteria.length > 0 && (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $['workflow.uncovered'], {
                    criteria: plan.uncoveredCriteria.join(', '),
                  })}
                </p>
              )}
            </div>
          ) : (
            <p className="m-0 text-muted-foreground">{t(($) => $['workflow.noTemplate'])}</p>
          )
        }
      </QueryContent>
      {editing && (
        <WorkflowTemplateEditor
          organizationSlug={organizationSlug}
          openingSlug={openingSlug}
          initial={editing.template}
          onClose={() => setEditing(undefined)}
          canPublishAndUse={workflow.isSuccess && !current && !authoringPending}
          onPublished={(template, useOnOpening) => {
            if (useOnOpening) adopt.mutate({ template, expectedVersion: 0 });
            setChoice(template);
            setEditing(undefined);
            void client.invalidateQueries({ queryKey: templatesKey });
          }}
        />
      )}
    </section>
  );
}
