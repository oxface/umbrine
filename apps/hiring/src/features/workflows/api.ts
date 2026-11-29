import { client } from '@umbrine/api-client';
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
export const hireHandoffKey = (account: string, organization: string, consideration: string) => [
  'hire-handoff',
  account,
  organization,
  consideration,
];

export const workflowsApi = {
  templates: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/workflow-templates', {
      params: { path: { organizationSlug } },
    }),
  publish: (organizationSlug: string, body: Schema['PublishHiringWorkflowTemplate']) =>
    client.POST('/api/organizations/{organizationSlug}/hiring/workflow-templates', {
      params: { path: { organizationSlug } },
      body,
    }),
  opening: (organizationSlug: string, openingSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow', {
      params: { path: { organizationSlug, openingSlug } },
    }),
  adopt: (organizationSlug: string, openingSlug: string, body: Schema['AdoptHiringWorkflow']) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow', {
      params: { path: { organizationSlug, openingSlug } },
      body,
    }),
  saveBlueprint: (
    organizationSlug: string,
    openingSlug: string,
    body: Schema['SaveHiringWorkflowBlueprint'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/workflow/blueprint',
      {
        params: { path: { organizationSlug, openingSlug } },
        body,
      },
    ),
  pipeline: (organizationSlug: string, considerationSlug: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline',
      {
        params: { path: { organizationSlug, considerationSlug } },
      },
    ),
  begin: (
    organizationSlug: string,
    considerationSlug: string,
    templateRevision: WorkflowTemplate['revision'],
    planVersion: OpeningWorkflow['version'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline',
      {
        params: { path: { organizationSlug, considerationSlug } },
        body: { templateRevision, planVersion },
      },
    ),
  members: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/considerations/pipeline-members', {
      params: { path: { organizationSlug } },
    }),
  assign: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['AssignHiringStage'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline/assignment',
      {
        params: { path: { organizationSlug, considerationSlug } },
        body,
      },
    ),
  record: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['RecordHiringPipelineAction'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/pipeline/actions',
      {
        params: { path: { organizationSlug, considerationSlug } },
        body,
      },
    ),
  handoff: (organizationSlug: string, considerationSlug: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/hire-handoff',
      {
        params: { path: { organizationSlug, considerationSlug } },
      },
    ),
  applyHandoff: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schema['ApplyHireEmploymentHandoff'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/hire-handoff',
      {
        params: { path: { organizationSlug, considerationSlug } },
        body,
      },
    ),
};

export function activityKeyFor(stagePosition: number, interviewPosition: number) {
  return stagePosition * 10 + interviewPosition + 1;
}
