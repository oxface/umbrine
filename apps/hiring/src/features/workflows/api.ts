import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type WorkflowTemplate = Schema['HiringWorkflowTemplate'];
export type WorkflowStage = Schema['HiringWorkflowStage'];
export type OpeningWorkflow = Schema['OpeningHiringWorkflow'];
export type Pipeline = Schema['HiringPipelineDetail'];
export type PipelineAction = Schema['HiringPipelineAction'];
export type HireHandoff = Schema['HireEmploymentHandoff'];

export const openingWorkflowKey = (account: string, organization: string, opening: string) => [
  'opening-workflow',
  account,
  organization,
  opening,
];
export const pipelineKey = (account: string, organization: string, consideration: string) => [
  'hiring-pipeline',
  account,
  organization,
  consideration,
];

export const workflowsApi = {
  templates: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/workflow-templates', {
        params: { path: { organizationSlug } },
      }),
    ),
  publish: (organizationSlug: string, body: Schema['PublishHiringWorkflowTemplate']) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/workflow-templates', {
        params: { path: { organizationSlug } },
        body,
      }),
    ),
  opening: (organizationSlug: string, openingSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow', {
        params: { path: { organizationSlug, openingSlug } },
      }),
    ),
  adopt: (organizationSlug: string, openingSlug: string, body: Schema['AdoptHiringWorkflow']) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow', {
        params: { path: { organizationSlug, openingSlug } },
        body,
      }),
    ),
  saveBlueprint: (
    organizationSlug: string,
    openingSlug: string,
    body: Schema['SaveHiringWorkflowBlueprint'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow/blueprint',
        {
          params: { path: { organizationSlug, openingSlug } },
          body,
        },
      ),
    ),
  pipeline: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline',
        {
          params: { path: { organizationSlug, considerationSlug } },
        },
      ),
    ),
  begin: (
    organizationSlug: string,
    considerationSlug: string,
    templateRevision: WorkflowTemplate['revision'],
    planVersion: OpeningWorkflow['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline',
        {
          params: { path: { organizationSlug, considerationSlug } },
          body: { templateRevision, planVersion },
        },
      ),
    ),
  members: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/considerations/pipeline-members', {
        params: { path: { organizationSlug } },
      }),
    ),
  assign: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['AssignHiringStage'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline/assignment',
        {
          params: { path: { organizationSlug, considerationSlug } },
          body,
        },
      ),
    ),
  record: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['RecordHiringPipelineAction'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline/actions',
        {
          params: { path: { organizationSlug, considerationSlug } },
          body,
        },
      ),
    ),
  handoff: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/hire-handoff',
        {
          params: { path: { organizationSlug, considerationSlug } },
        },
      ),
    ),
  applyHandoff: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['ApplyHireEmploymentHandoff'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/hire-handoff',
        {
          params: { path: { organizationSlug, considerationSlug } },
          body,
        },
      ),
    ),
};

export function activityKeyFor(stagePosition: number, interviewPosition: number) {
  return stagePosition * 10 + interviewPosition + 1;
}
